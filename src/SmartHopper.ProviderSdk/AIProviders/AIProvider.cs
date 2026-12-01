/*
 * SmartHopper - AI-powered Grasshopper Plugin
 * Copyright (C) 2024-2026 Marc Roca Musach
 *
 * This library is free software; you can redistribute it and/or
 * modify it under the terms of the GNU Lesser General Public
 * License as published by the Free Software Foundation; either
 * version 3 of the License, or (at your option) any later version.
 *
 * This library is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
 * Lesser General Public License for more details.
 *
 * You should have received a copy of the GNU Lesser General Public License
 * along with this library; if not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SmartHopper.ProviderSdk.AICall.Batch;
using SmartHopper.ProviderSdk.AICall.Core;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;
using SmartHopper.ProviderSdk.AICall.Core.Requests;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AICall.Metrics;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Hosting;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Settings;
using SmartHopper.ProviderSdk.Streaming;
using SmartHopper.ProviderSdk.Utils;
namespace SmartHopper.ProviderSdk.AIProviders
{
    /// <summary>
    /// Base class for AI providers, encapsulating common logic.
    /// </summary>
    /// <typeparam name="T">The type of the derived provider class.</typeparam>
    public abstract class AIProvider<T> : AIProvider
        where T : AIProvider<T>
    {
        private static readonly Lazy<T> InstanceValue = new (() =>
        {
            try
            {
                var instance = Activator.CreateInstance(typeof(T), nonPublic: true) as T;
                if (instance == null)
                {
                    throw new InvalidOperationException($"Failed to create instance of {typeof(T).FullName}. Activator.CreateInstance returned null.");
                }

                return instance;
            }
            catch (TargetInvocationException tie) when (tie.InnerException != null)
            {
                Logger.For<T>().Exception(tie.InnerException, "Constructor threw exception");
                throw tie.InnerException;
            }
            catch (Exception ex)
            {
                Logger.For<T>().Exception(ex, "Failed to create instance");
                throw;
            }
        });

        /// <summary>
        /// Gets the typed logger for this provider.
        /// </summary>
        protected new ILogger<T> Log { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AIProvider{T}"/> class.
        /// Protected constructor to enforce the singleton pattern.
        /// </summary>
        protected AIProvider()
        {
            this.Log = Logger.For<T>();
        }

        /// <summary>
        /// Builds an absolute Uri for a provider endpoint using <see cref="DefaultServerUrl"/>.
        /// Ensures consistent normalization across call and streaming paths.
        /// </summary>
        /// <param name="endpoint">Absolute URL or provider-relative endpoint (with or without leading '/').</param>
        /// <returns>Absolute <see cref="Uri"/> for the request.</returns>
        public override Uri BuildFullUrl(string endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new ArgumentException("Endpoint cannot be null or empty", nameof(endpoint));
            }

            // On macOS, Uri.TryCreate with UriKind.Absolute treats paths like
            // "/chat/completions" as file:///chat/completions.
            // For security reasons, only accept HTTP(S) schemes for API endpoints.
            // This prevents file:// URIs and other potentially unsafe schemes.
            if (Uri.TryCreate(endpoint, UriKind.Absolute, out Uri abs)
                && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps))
            {
                return abs;
            }

            var baseUri = this.DefaultServerUrl ?? throw new InvalidOperationException($"DefaultServerUrl is not configured for provider {this.Name}.");

            // Normalization of baseUri to ensure it ends with a trailing slash
            if (!baseUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal))
            {
                baseUri = new Uri(baseUri.AbsoluteUri + "/");
            }

            var relative = endpoint.StartsWith("/", StringComparison.Ordinal) ? endpoint.Substring(1) : endpoint;

            return new Uri(baseUri, relative);
        }

        /// <summary>
        /// Gets the singleton instance of the provider.
        /// </summary>
        public static T Instance => InstanceValue.Value;
    }

    /// <summary>
    /// Base class for AI providers, encapsulating common logic.
    /// </summary>
    public abstract class AIProvider : IAIProvider
    {
        private Dictionary<string, object> _injectedSettings;
        private Dictionary<string, object> _defaultSettings;

        // Serializes every access to _injectedSettings. UI threads read provider settings
        // (settings-page refresh, descriptors) while background connection/request workers
        // write them, so the plain Dictionary must never be read and mutated concurrently.
        private readonly object _settingsLock = new object();

        // Recursion guard to prevent infinite loops during settings access
        [ThreadStatic]
        private static HashSet<string> _currentlyGettingSettings;

        // Streaming adapter cache to avoid reflection on every streaming request
        private IStreamingAdapter _cachedStreamingAdapter;
        private bool _streamingAdapterProbed;

        /// <summary>
        /// Initializes a new instance of the <see cref="AIProvider"/> class.
        /// </summary>
        protected AIProvider()
        {
            this.Log = Logger.For(this.GetType());
        }

        /// <summary>
        /// Gets a typed logger using the concrete provider type as category.
        /// </summary>
        protected ILogger Log { get; }

        /// <summary>
        /// Gets the full name of the concrete provider type to use as a log category.
        /// </summary>
        private string LogCategory => this.GetType().FullName;

        /// <inheritdoc/>
        public abstract string Name { get; }

        /// <inheritdoc/>
        public abstract Image Icon { get; }

        /// <inheritdoc/>
        public abstract bool IsEnabled { get; }

        /// <inheritdoc/>
        public abstract bool IsConfigured { get; }

        /// <inheritdoc/>
        public virtual string? AuthenticationErrorMessage => null;

        /// <summary>
        /// Gets the default server URL for the provider.
        /// </summary>
        public abstract Uri DefaultServerUrl { get; }

        /// <inheritdoc/>
        public IAIProviderModels Models { get; set; }

        /// <inheritdoc/>
        public virtual async Task InitializeProviderAsync()
        {
            try
            {
                // STEP 1: Register models FIRST to make them available for default value resolution
                // Prevent reloading capabilities if already initialized
                if (!AIModelCapabilityRegistry.Instance.HasProviderCapabilities(this.Name))
                {
                    Logger.For<AIProvider>().Trace($"[{this.Name}] Registering model capabilities");

                    // Retrieve full model metadata and register each model
                    var models = await this.Models.RetrieveModels().ConfigureAwait(false);
                    if (models != null)
                    {
                        foreach (var m in models)
                        {
                            if (m == null) continue;

                            // Ensure provider name is set and normalized
                            if (string.IsNullOrWhiteSpace(m.Provider))
                            {
                                m.Provider = this.Name.ToLowerInvariant();
                            }

                            AIModelCapabilityRegistry.Instance.SetCapabilities(m);
                            Logger.For<AIProvider>().Trace($"[{this.Name}] Registered model {m.Model} with capabilities {m.Capabilities.ToDetailedString()} and default {m.Default.ToDetailedString()}");
                        }
                    }
                }
                else
                {
                    Logger.For<AIProvider>().Warning($"[{this.Name}] Capabilities already initialized, skipping reload");
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Error during model registration: {ex.Message}");

                // Continue initialization even if model registration fails
            }

            // STEP 2: Now load settings with models available for lazy default resolution.
            // Settings are retrieved through the host-injected per-provider settings store so
            // the SDK does not depend on the host's SmartHopperSettings type.
            var settingsStore = ProviderSdkHost.SettingsStoreFactory(this.Name);
            var settingsDict = settingsStore?.GetAll() ?? new Dictionary<string, object>();

            // Load default values to a separate dictionary to prevent circular dependencies during retrieval
            this._defaultSettings = new Dictionary<string, object>();
            try
            {
                var descriptors = this.GetSettingDescriptors();
                foreach (var descriptor in descriptors)
                {
                    if (descriptor.DefaultValue != null)
                    {
                        this._defaultSettings[descriptor.Name] = descriptor.DefaultValue;

                        // Also add to settingsDict if not already present
                        if (!settingsDict.ContainsKey(descriptor.Name))
                        {
                            settingsDict[descriptor.Name] = descriptor.DefaultValue;
                            Logger.For<AIProvider>().Trace($"[{this.Name}] Applied default value for setting '{descriptor.Name}': {descriptor.DefaultValue}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Warning: Could not load default values during initialization: {ex.Message}");

                // Continue initialization even if default value loading fails
            }

            // Apply all settings (stored + defaults) to the provider
            this.RefreshCachedSettings(settingsDict is Dictionary<string, object> concrete
                ? concrete
                : new Dictionary<string, object>(settingsDict));
        }

        /// <inheritdoc/>
        public abstract string Encode(AIRequestCall request);

        /// <inheritdoc/>
        public abstract string Encode(IAIInteraction interaction);

        /// <summary>
        /// Encode multiple interactions.
        /// </summary>
        /// <param name="interactions">The interactions to encode.</param>
        /// <returns>The encoded string.</returns>
        public virtual string Encode(List<IAIInteraction> interactions)
        {
            var result = string.Empty;
            foreach (var interaction in interactions)
            {
                result += this.Encode(interaction);
            }

            return result;
        }

        /// <summary>
        /// Merges System and Summary interactions into a single System interaction.
        /// Summary interactions are appended to the System prompt with a separator.
        /// Projected interactions (<see cref="IAIModelProjectedInteraction"/>) are first converted into user text
        /// via <see cref="InteractionModelProjection.Project"/>.
        /// </summary>
        /// <param name="interactions">The interactions to process.</param>
        /// <returns>A new list with System and Summary merged.</returns>
        protected List<IAIInteraction> MergeSystemAndSummary(IReadOnlyList<IAIInteraction> interactions)
        {
            if (interactions == null || interactions.Count == 0)
            {
                return new List<IAIInteraction>();
            }

            // Convert projected interactions (e.g. document events) into provider-encodable user text.
            interactions = InteractionModelProjection.Project(interactions);

            var result = new List<IAIInteraction>();
            AIInteractionText systemInteraction = null;
            var summaries = new List<AIInteractionText>();

            // First pass: collect System and Summary interactions
            foreach (var interaction in interactions)
            {
                if (interaction.Agent == AIAgent.System && interaction is AIInteractionText systemText)
                {
                    systemInteraction = systemText;
                }
                else if (interaction.Agent == AIAgent.Summary && interaction is AIInteractionText summaryText)
                {
                    summaries.Add(summaryText);
                }
            }

            // Build merged system message if we have summaries
            if (summaries.Count > 0)
            {
                var mergedContent = new StringBuilder();

                // Add original system prompt
                if (systemInteraction != null && !string.IsNullOrWhiteSpace(systemInteraction.Content))
                {
                    mergedContent.AppendLine(systemInteraction.Content);
                    mergedContent.AppendLine();
                }

                // Add separator and summaries
                mergedContent.AppendLine("---");
                mergedContent.AppendLine("This is a summary of the previous messages in the conversation:");
                mergedContent.AppendLine();

                foreach (var summary in summaries)
                {
                    if (!string.IsNullOrWhiteSpace(summary.Content))
                    {
                        mergedContent.AppendLine(summary.Content);
                        mergedContent.AppendLine();
                    }
                }

                // Create merged system interaction
                var merged = new AIInteractionText
                {
                    Agent = AIAgent.System,
                    Content = mergedContent.ToString().TrimEnd(),
                    Time = systemInteraction?.Time ?? DateTime.UtcNow,
                };

                result.Add(merged);
            }
            else if (systemInteraction != null)
            {
                // No summaries, just add the original system interaction
                result.Add(systemInteraction);
            }

            // Second pass: add all non-System, non-Summary interactions
            foreach (var interaction in interactions)
            {
                if (interaction.Agent != AIAgent.System && interaction.Agent != AIAgent.Summary)
                {
                    result.Add(interaction);
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public abstract List<IAIInteraction> Decode(JObject response);

        /// <summary>
        /// Runs the provider's wire preparation asynchronously. This entry point owns
        /// the immutability contract: it detaches an execution copy of the caller's
        /// request and hands only that copy to <see cref="PreCallCoreAsync"/>, so
        /// provider implementations can never mutate caller-owned state. The returned
        /// request's <see cref="AIRequestCall.Source"/> points at the canonical request.
        /// </summary>
        /// <param name="request">The caller's logical request. Never mutated.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The prepared outbound request to use for the provider call.</returns>
        public async Task<AIRequestCall> PreCallAsync(AIRequestCall request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (request == null)
            {
                return request!;
            }

            // Detach once, centrally: providers resolve transport fields on an execution
            // copy so the caller's request keeps its semantic state (origin label,
            // unresolved endpoint).
            var outbound = request.CreateExecutionCopy();

            var prepared = await this.PreCallCoreAsync(outbound, cancellationToken).ConfigureAwait(false) ?? outbound;
            if (ReferenceEquals(prepared, request))
            {
                // A provider handed back the caller's instance instead of the detached
                // copy — a contract violation that would mutate caller state.
                throw new InvalidOperationException(
                    $"[{this.Name}] PreCallCoreAsync returned the input request instance; providers must mutate and return the detached copy they receive.");
            }

            return prepared;
        }

        /// <summary>
        /// Resolves the provider's wire transport fields (endpoint, HTTP method,
        /// authentication, content type, headers) on the given request. Called only by
        /// <see cref="PreCallAsync"/>, which guarantees <paramref name="outbound"/> is
        /// already a detached execution copy — implementations may mutate and return it
        /// freely, or substitute a different prepared request.
        /// </summary>
        /// <param name="outbound">A detached execution copy owned by this call.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The prepared outbound request.</returns>
        protected virtual Task<AIRequestCall> PreCallCoreAsync(AIRequestCall outbound, CancellationToken cancellationToken)
        {
            // Ensure provider is attached if missing so callers can simply do provider.Call(request).
            if (string.IsNullOrWhiteSpace(outbound.Provider))
            {
                outbound.Provider = this.Name;
            }

            return Task.FromResult(outbound);
        }

        /// <inheritdoc/>
        public async Task<IAIReturn> Call(AIRequestCall request, CancellationToken cancellationToken = default)
        {
            // Start stopwatch
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // Execute PreCall: wire preparation resolves transport fields on a detached
            // copy; the caller's request instance is never mutated.
            var outbound = await this.PreCallAsync(request, cancellationToken).ConfigureAwait(false) ?? request;

            // Ensure the provider is configured before attempting any API call.
            // This is computed from the persisted settings, so it stays in sync with the current environment.
            if (!this.IsConfigured)
            {
                stopwatch.Stop();
                var configurationError = new AIReturn();
                var configurationMetrics = new AIMetrics
                {
                    FinishReason = "error",
                    CompletionTime = stopwatch.Elapsed.TotalSeconds,
                };

                configurationError.CreateError($"{this.Name} provider is not configured. Please set the required provider settings in SmartHopper settings.", outbound, configurationMetrics);

                return configurationError;
            }

            // Validate request before calling the API (structured messages)
            (bool isValid, List<SHRuntimeMessage> messages) = outbound.IsValid();
            if (!isValid)
            {
                stopwatch.Stop();
                var result = new AIReturn();
                var metrics = new AIMetrics
                {
                    FinishReason = "error",
                    CompletionTime = stopwatch.Elapsed.TotalSeconds,
                };

                // Create error; request validation messages (errors) will appear via AIReturn.Messages (Request.Messages)
                result.CreateError("The request is not valid", outbound, metrics);

                return result;
            }


            // Wire preparation must resolve a destination before HTTP.
            if (string.IsNullOrWhiteSpace(outbound.Endpoint))
            {
                stopwatch.Stop();
                var endpointError = new AIReturn();
                var endpointMetrics = new AIMetrics
                {
                    FinishReason = "error",
                    CompletionTime = stopwatch.Elapsed.TotalSeconds,
                };

                endpointError.CreateError($"{this.Name} did not resolve a wire endpoint for this request.", outbound, endpointMetrics);

                return endpointError;
            }


            // Execute CallApi — through the streaming adapter when the request declares
            // streaming intent (set by the caller or by the provider in PreCallAsync).
            IAIReturn response;
            var streamingAdapter = outbound.WantsStreaming ? this.GetStreamingAdapter() : null;
            if (streamingAdapter != null)
            {
                response = await this.CallApiStreaming(outbound, streamingAdapter, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                response = await this.CallApi(outbound, cancellationToken).ConfigureAwait(false);
            }

            // For backoffice/admin-style calls, return raw without chat decoding or timestamping
            if (outbound.RequestKind == AIRequestKind.Backoffice)
            {
                // Stop local timing but avoid setting completion time in response as requested
                stopwatch.Stop();
                return response;
            }

            // Add provider specific metrics
            stopwatch.Stop();
            response.SetCompletionTime(stopwatch.Elapsed.TotalSeconds);

            // Execute PostCall
            response = this.PostCall(response);

            return response;
        }

        /// <inheritdoc/>
        public virtual IAIReturn PostCall(IAIReturn response)
        {
            return response;
        }

        /// <summary>
        /// Runs the shared outbound pipeline on one request and returns its
        /// provider-encoded body: <see cref="PreCallAsync"/>, the outbound gate
        /// (<see cref="AIRequestPreparation.ValidateOutboundRequest"/>, the same
        /// gate <see cref="AIRequestCall.Exec"/> enforces — required for every
        /// submit path that bypasses Exec, such as batch queues), then
        /// <see cref="Encode(AIRequestCall)"/>.
        /// <see cref="IAIBatchProvider"/> implementations must encode items through
        /// this single pipeline instead of reading
        /// <see cref="AIRequestCall.EncodedRequestBody"/>, which is empty for
        /// requests that never passed validation.
        /// </summary>
        /// <param name="request">The request to prepare, validate and encode.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The prepared request together with its encoded JSON body.</returns>
        /// <exception cref="InvalidOperationException">
        /// The request failed the outbound gate or encoded to an empty body.
        /// </exception>
        protected async Task<(AIRequestCall PreparedRequest, JObject Body)> EncodeBatchItemAsync(AIRequestCall request, CancellationToken cancellationToken)
        {
            var prepared = await this.PreCallAsync(request, cancellationToken).ConfigureAwait(false);

            var problems = AIRequestPreparation.ValidateOutboundRequest(prepared);
            var errors = problems?
                .Where(m => m != null && m.Severity == SHRuntimeMessageSeverity.Error)
                .ToList();
            if (errors != null && errors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"[{this.Name}] Batch item is not valid: {string.Join("; ", errors.Select(e => e.Message))}");
            }

            var encoded = this.Encode(prepared);
            if (string.IsNullOrWhiteSpace(encoded))
            {
                throw new InvalidOperationException($"[{this.Name}] Provider encoder produced an empty request body.");
            }

            return (prepared, JObject.Parse(encoded));
        }

        /// <summary>
        /// Refreshes the provider's cached settings by merging the input settings with existing cached settings.
        /// </summary>
        /// <param name="settings">The new settings to merge with existing cached settings.</param>
        /// <remarks>
        /// This method preserves any settings that were added by the provider itself (e.g., via SetSetting)
        /// while updating settings from external sources like the UI or configuration files.
        /// Input settings take precedence over existing cached settings for matching keys.
        /// </remarks>
        public void RefreshCachedSettings(Dictionary<string, object> settings)
        {
            if (this._injectedSettings == null)
            {
                this.ResetCachedSettings(settings);
                return;
            }

            if (settings != null)
            {
                lock (this._settingsLock)
                {
                    foreach (var kvp in settings)
                    {
                        this._injectedSettings[kvp.Key] = kvp.Value;
                    }
                }
            }
        }

        /// <inheritdoc/>
        public virtual IEnumerable<SettingDescriptor> GetSettingDescriptors()
        {
            var ui = ProviderSdkHost.ProviderRegistry.GetProviderSettings(this.Name);
            return ui != null ? ui.GetSettingDescriptors() : Enumerable.Empty<SettingDescriptor>();
        }

        /// <inheritdoc/>
        public virtual IEnumerable<ProviderSurfaceElement> GetSurface()
        {
            var ui = ProviderSdkHost.ProviderRegistry.GetProviderSettings(this.Name);
            if (ui != null)
            {
                return ui.GetSurface();
            }

            return this.GetSettingDescriptors()
                .Where(descriptor => descriptor != null && !descriptor.IsHidden)
                .Select(descriptor => new BoundSettingElement(descriptor));
        }

        /// <summary>
        /// Gets a setting value, with type conversion and fallback to default.
        /// </summary>
        /// <typeparam name="T">The expected type of the setting.</typeparam>
        /// <param name="key">The setting key.</param>
        /// <returns>The setting value, or default if not found.</returns>
        protected T GetSetting<T>(string key)
        {
            // Initialize recursion guard if needed
            if (_currentlyGettingSettings == null)
            {
                _currentlyGettingSettings = new HashSet<string>();
            }

            var settingKey = $"{this.Name}.{key}";

            // Check for recursion
            if (_currentlyGettingSettings.Contains(settingKey))
            {
                Logger.For<AIProvider>().Trace($"[AIProvider] Recursion detected for {settingKey}, returning default to break cycle");
                return default;
            }

            try
            {
                _currentlyGettingSettings.Add(settingKey);

                object value;
                bool found;
                lock (this._settingsLock)
                {
                    if (this._injectedSettings == null)
                    {
                        found = false;
                        value = null;
                    }
                    else
                    {
                        found = this._injectedSettings.TryGetValue(key, out value);
                    }
                }

                if (this._injectedSettings == null)
                {
                    Logger.For<AIProvider>().Trace($"Warning: Settings not initialized for {this.Name}");
                    return default;
                }

                if (!found || value == null)
                {
                    // Try to get the default value from the descriptor
                    var descriptor = this.GetSettingDescriptors().FirstOrDefault(d => d.Name == key);
                    if (descriptor?.DefaultValue != null && descriptor.DefaultValue is T defaultValue)
                    {
                        return defaultValue;
                    }

                    return default;
                }

                // Handle type conversion
                try
                {
                    if (value is T typedValue)
                    {
                        return typedValue;
                    }
                    else if (typeof(T) == typeof(int) && int.TryParse(value.ToString(), out var intValue))
                    {
                        return (T)(object)intValue;
                    }
                    else if (typeof(T) == typeof(bool) && bool.TryParse(value.ToString(), out var boolValue))
                    {
                        return (T)(object)boolValue;
                    }
                    else if (typeof(T) == typeof(string))
                    {
                        return (T)(object)value.ToString();
                    }
                    else if (typeof(T) == typeof(double) && double.TryParse(value.ToString(), out var doubleValue))
                    {
                        return (T)(object)doubleValue;
                    }
                    else
                    {
                        Logger.For<AIProvider>().Warning($"Warning: Failed to convert {key} to {typeof(T).Name} for provider {this.Name}");
                        return default;
                    }
                }
                catch (Exception ex)
                {
                    Logger.For<AIProvider>().Exception(ex, $"Error getting setting {key} for provider {this.Name}: {ex.Message}");
                    return default;
                }
            }
            finally
            {
                _currentlyGettingSettings.Remove(settingKey);
            }
        }

        /// <summary>
        /// Gets the credential used for request authentication.
        /// </summary>
        /// <returns>The credential string, or <see cref="string.Empty"/> if not configured.</returns>
        protected virtual string GetApiKey()
        {
            return this.GetSetting<string>("ApiKey") ?? string.Empty;
        }

        /// <summary>
        /// Resolves the credential used for request authentication just-in-time. Providers
        /// holding multiple credential types can select one from the request's non-secret
        /// credential tag; credentials themselves must never be stored on the request.
        /// </summary>
        /// <param name="request">The request being executed.</param>
        /// <returns>The credential string, or <see cref="string.Empty"/> if not configured.</returns>
        protected virtual string GetRequestCredential(AIRequestCall request)
        {
            return this.GetApiKey();
        }

        /// <summary>
        /// Returns an alternate credential for a single retry when a bearer-authenticated
        /// request is rejected with HTTP 401 or 403. Providers holding more than one
        /// credential type (for example a signed-in OAuth token plus a direct API key)
        /// can use this to fall back when the primary credential fails. The default
        /// returns <c>null</c>, which disables the retry.
        /// </summary>
        /// <param name="request">The request whose primary credential was rejected.</param>
        /// <returns>The alternate credential to retry with, or <c>null</c> for no retry.</returns>
        protected virtual string? GetAuthFallbackCredential(AIRequestCall request)
        {
            return null;
        }

        /// <summary>
        /// Creates the request shape used for the fallback-credential retry. Providers whose
        /// encoded body depends on the selected credential should return an execution copy
        /// with the fallback credential slot selected; secrets must still not be copied onto
        /// the request.
        /// </summary>
        /// <param name="request">The request whose primary credential was rejected.</param>
        /// <returns>The request to encode for the fallback retry.</returns>
        protected virtual AIRequestCall CreateAuthFallbackRequest(AIRequestCall request)
        {
            return request;
        }

        /// <summary>
        /// Loads the provider icon from a raw byte array, returning a decoupled <see cref="Image"/>.
        /// </summary>
        /// <param name="iconBytes">The icon bytes, or null/empty to use a fallback.</param>
        /// <returns>A decoupled <see cref="Image"/>, or a 1×1 fallback on failure.</returns>
        protected Image LoadIconFromResources(byte[] iconBytes)
        {
            if (iconBytes == null || iconBytes.Length == 0)
            {
                return this.CreateFallbackIcon();
            }

            try
            {
                using (var ms = new MemoryStream(iconBytes))
                using (var img = Image.FromStream(ms))
                {
                    return new Bitmap(img);
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Icon load error: {ex.Message}");
                return this.CreateFallbackIcon();
            }
        }

        /// <summary>
        /// Loads the provider icon from an existing <see cref="Image"/> resource, returning a decoupled copy.
        /// </summary>
        /// <param name="image">The image, or null to use a fallback.</param>
        /// <returns>A decoupled <see cref="Image"/>, or a 1×1 fallback on failure.</returns>
        protected Image LoadIconFromResources(Image image)
        {
            if (image == null)
            {
                return this.CreateFallbackIcon();
            }

            try
            {
                return new Bitmap(image);
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Icon load error: {ex.Message}");
                return this.CreateFallbackIcon();
            }
        }

        /// <summary>
        /// Creates a minimal 1×1 fallback icon.
        /// </summary>
        /// <returns>A 1×1 <see cref="Bitmap"/>.</returns>
        private Image CreateFallbackIcon()
        {
            return new Bitmap(1, 1);
        }

        /// <inheritdoc/>
        public string GetDefaultModel(AICapability requiredCapability = AICapability.Text2Text, bool useSettings = true)
        {
            // Read the injected settings cache directly instead of GetSetting("Model"):
            // the Model descriptor's lazy default calls this method, so routing back
            // through GetSetting re-enters it and trips the recursion guard on every
            // unconfigured provider read.
            string? modelFromSettings = null;
            if (useSettings)
            {
                lock (this._settingsLock)
                {
                    if (this._injectedSettings != null
                        && this._injectedSettings.TryGetValue("Model", out var rawModel)
                        && rawModel != null)
                    {
                        modelFromSettings = rawModel.ToString();
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(modelFromSettings)
                && AIModelCapabilityRegistry.Instance.ValidateCapabilities(this.Name, modelFromSettings, requiredCapability))
            {
                return modelFromSettings;
            }

            // Else, try to get default model from AIModelCapabilityRegistry that matches the required capabilities
            string modelFromProviderDefault = AIModelCapabilityRegistry.Instance.GetDefaultModel(this.Name, requiredCapability);

            if (!string.IsNullOrWhiteSpace(modelFromProviderDefault))
            {
                return modelFromProviderDefault;
            }

            return null;
        }

        /// <inheritdoc/>
        public virtual string SelectModel(AICapability requiredCapability, string requestedModel)
        {
            // Prefer provider-configured default from settings when compatible
            var preferredDefault = this.GetDefaultModel(requiredCapability, useSettings: true);

            // Delegate to centralized selection policy to avoid duplication
            var selected = AIModelCapabilityRegistry.Instance.SelectBestModel(this.Name, requestedModel, requiredCapability, preferredDefault);
            return selected ?? string.Empty;
        }

        /// <summary>
        /// Sets a setting value for this provider with automatic provider scoping and persistence.
        /// </summary>
        /// <param name="key">The setting key.</param>
        /// <param name="value">The setting value to store.</param>
        /// <remarks>
        /// This method automatically scopes the setting to the current provider (using this.Name)
        /// and integrates with the existing encryption system for secret settings.
        /// The setting is both updated in the local cache and persisted to disk.
        /// </remarks>
        protected void SetSetting(string key, object value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                Logger.For<AIProvider>().Warning($"Warning: Cannot set setting with empty key for provider {this.Name}");
                return;
            }

            try
            {
                // Update the local injected settings cache
                lock (this._settingsLock)
                {
                    if (this._injectedSettings == null)
                    {
                        this._injectedSettings = new Dictionary<string, object>();
                    }

                    this._injectedSettings[key] = value;
                }

                // Persist to the global settings via the host-injected per-provider store
                var store = ProviderSdkHost.SettingsStoreFactory(this.Name);
                store?.Set(key, value);

                Logger.For<AIProvider>().Trace($"[{this.Name}] Setting '{key}' updated and persisted");
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"Error setting '{key}' for provider {this.Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Flushes pending provider setting writes to durable storage. <see cref="SetSetting"/>
        /// updates the store immediately but the backing file is only written when
        /// <see cref="IProviderSettingsStore.Save"/> runs, so providers that mutate settings
        /// outside the settings dialog (e.g. OAuth token refreshes) must call this.
        /// </summary>
        protected void SaveSettings()
        {
            try
            {
                ProviderSdkHost.SettingsStoreFactory(this.Name)?.Save();
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"Error saving settings for provider {this.Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Checks whether the specified provider setting is present and non-empty in the persisted settings.
        /// This reads directly from storage, not the in-memory cache, so it reflects the current configuration.
        /// </summary>
        /// <param name="settingName">The setting key to check.</param>
        /// <returns>True if the setting has a non-empty value; otherwise, false.</returns>
        protected bool IsSettingConfigured(string settingName)
        {
            var settings = ProviderSdkHost.SettingsStoreFactory?.Invoke(this.Name)?.GetAll();
            if (settings == null || !settings.TryGetValue(settingName, out var value) || value == null)
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(value.ToString());
        }

        /// <summary>
        /// Checks whether the specified provider setting is a valid absolute HTTP(S) URL in the persisted settings.
        /// This reads directly from storage, not the in-memory cache, so it reflects the current configuration.
        /// </summary>
        /// <param name="settingName">The setting key to check.</param>
        /// <returns>True if the setting is a valid HTTP(S) URL; otherwise, false.</returns>
        protected bool IsUrlSettingConfigured(string settingName)
        {
            var settings = ProviderSdkHost.SettingsStoreFactory?.Invoke(this.Name)?.GetAll();
            if (settings == null || !settings.TryGetValue(settingName, out var value) || value == null)
            {
                return false;
            }

            var url = value.ToString();
            return !string.IsNullOrWhiteSpace(url)
                && Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        /// <summary>
        /// Gets all formatted tools with the default filter.
        /// </summary>
        /// <returns>A JArray of formatted tool function definitions.</returns>
        protected JArray GetFormattedTools()
        {
            // When no tool filter is specified, return all tools
            return this.GetFormattedTools("*");
        }

        /// <summary>
        /// Creates an <see cref="HttpClient"/> from the configured
        /// <see cref="ProviderSdkHost.HttpClientFactory"/> for this provider.
        /// </summary>
        /// <param name="timeout">The total request timeout.</param>
        /// <returns>An <see cref="HttpClient"/> configured for the provider.</returns>
        /// <remarks>
        /// This is the single source of truth for provider HTTP client creation.
        /// Callers own the returned client and should dispose it.
        /// </remarks>
        protected internal HttpClient CreateHttpClient(TimeSpan timeout)
        {
            return ProviderSdkHost.HttpClientFactory.CreateClient(this.Name, timeout);
        }

        /// <summary>
        /// Creates an HttpClient configured for batch operations with the specified timeout.
        /// The timeout should be resolved by RequestTimeoutPolicy before calling this method.
        /// If no timeout is provided, falls back to <see cref="TimeoutDefaults.DefaultTimeoutSeconds"/>.
        /// </summary>
        /// <param name="requestTimeoutSeconds">Optional per-request timeout in seconds. If not provided, defaults to <see cref="TimeoutDefaults.DefaultTimeoutSeconds"/>.</param>
        /// <returns>A new HttpClient with appropriate timeout configured.</returns>
        protected HttpClient CreateBatchHttpClient(int? requestTimeoutSeconds = null)
        {
            // Use provided timeout or shared default.
            // Actual timeout resolution from settings is handled by RequestTimeoutPolicy upstream.
            int timeoutSeconds = requestTimeoutSeconds ?? TimeoutDefaults.DefaultTimeoutSeconds;

            // Clamp to shared bounds
            timeoutSeconds = Math.Max(TimeoutDefaults.MinTimeoutSeconds, Math.Min(timeoutSeconds, TimeoutDefaults.MaxTimeoutSeconds));

            Logger.For<AIProvider>().Trace($"[{this.Name}] Batch HttpClient timeout set to {timeoutSeconds}s");

            return this.CreateHttpClient(TimeSpan.FromSeconds(timeoutSeconds));
        }

        /// <summary>
        /// Common tool formatting for function definitions.
        /// </summary>
        /// <param name="toolFilter">The filter to apply to tool categories.</param>
        /// <returns>A JArray of formatted tool function definitions matching the filter, or null if an error occurs.</returns>
        protected JArray GetFormattedTools(string toolFilter)
        {
            return this.GetFormattedTools(toolFilter, AIToolSurface.Direct);
        }

        /// <summary>
        /// Common tool formatting for function definitions on a specific execution surface.
        /// </summary>
        /// <param name="toolFilter">The filter to apply to tool categories.</param>
        /// <param name="surface">The requesting execution surface.</param>
        /// <returns>A JArray of formatted tool function definitions matching the filter and surface.</returns>
        protected JArray GetFormattedTools(string toolFilter, AIToolSurface surface)
        {
            try
            {
                ProviderSdkHost.ToolRegistry.DiscoverTools();
                var tools = ProviderSdkHost.ToolRegistry.GetTools();
                if (tools.Count == 0)
                {
                    Logger.For<AIProvider>().Trace("No tools available.");
                    return null;
                }

                var toolFilterObj = Filtering.Parse(toolFilter);
                var eligible = new List<ProviderToolDefinition>();
                foreach (var tool in tools.Values)
                {
                    if (!tool.Enabled || (tool.Surfaces & surface) == 0)
                    {
                        continue;
                    }

                    if (!toolFilterObj.ShouldIncludePath(tool.Category))
                    {
                        // Skip tools that don't match the filter
                        continue;
                    }

                    eligible.Add(tool);
                }

                // Progressive tool loading: a large eligible set goes on demand —
                // the curated tool names stay inline plus search_tools, and the
                // model discovers the rest through it. search_tools is appended
                // even when its own category sits outside the filter scope:
                // discovery must work regardless of the request's include set.
                if (eligible.Count > ProgressiveToolLoading.InlineThreshold
                    && tools.TryGetValue(ProgressiveToolLoading.SearchToolName, out var searchTool)
                    && searchTool.Enabled
                    && (searchTool.Surfaces & surface) != 0)
                {
                    var collapsed = eligible
                        .Where(t => ProgressiveToolLoading.AlwaysInlineToolNames.Contains(t.Name))
                        .ToList();

                    if (collapsed.All(t => !string.Equals(t.Name, searchTool.Name, StringComparison.Ordinal)))
                    {
                        collapsed.Add(searchTool);
                    }

                    Logger.For<AIProvider>().Trace($"[GetFormattedTools] progressive loading: {eligible.Count} eligible → {collapsed.Count} inline");
                    eligible = collapsed;
                }

                var toolsArray = new JArray();
                foreach (var tool in eligible)
                {
                    var parameters = JObject.Parse(tool.ParametersSchema);
                    if (parameters["properties"] is JObject properties
                        && properties["aim"] == null)
                    {
                        // Every tool may carry an optional model-written activity
                        // sentence ("aim", <7 words) shown on the collapsed chat
                        // bubble in place of the tool's deterministic label.
                        properties["aim"] = new JObject
                        {
                            ["type"] = "string",
                            ["description"] = "Optional short sentence (fewer than 7 words) describing the aim of this specific call, shown to the user in chat.",
                        };
                        properties["aim_done"] = new JObject
                        {
                            ["type"] = "string",
                            ["description"] = "Optional short sentence (fewer than 7 words) describing the completed outcome of this call, shown to the user in chat once the tool finishes.",
                        };
                    }

                    var toolObject = new JObject
                    {
                        ["type"] = "function",
                        ["function"] = new JObject
                        {
                            ["name"] = tool.Name,
                            ["description"] = tool.RichDescription,
                            ["parameters"] = parameters,
                        },
                    };

                    toolsArray.Add(toolObject);
                }

                Logger.For<AIProvider>().Trace($"[GetFormattedTools] {toolsArray.Count} tools formatted");

                return toolsArray;
            }
            catch (Exception ex)
            {
                Logger.For<AIProvider>().Exception(ex, $"Error formatting tools: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Builds a descriptive error message for a non-success HTTP response and classifies whether
        /// it should be surfaced as a network-style error (transient/connectivity) or as a provider error
        /// (client-side misuse such as auth/payload).
        /// </summary>
        /// <param name="statusCode">HTTP status code.</param>
        /// <param name="reasonPhrase">HTTP reason phrase or status enum name.</param>
        /// <param name="content">Raw response body for context.</param>
        /// <param name="providerName">Provider name to embed in the message.</param>
        /// <returns>Tuple of (enriched message, isNetworkLike). Network-like covers 5xx, 408 and 429.</returns>
        public static (string Message, bool IsNetworkLike) ClassifyHttpError(int statusCode, string reasonPhrase, string content, string providerName)
        {
            var hasJsonErrorDetail = TryGetJsonErrorDetail(content, out var jsonErrorDetail);
            var responseDetail = hasJsonErrorDetail ? jsonErrorDetail : $"Response: {content}";
            string message;
            bool isNetworkLike;
            switch (statusCode)
            {
                case 401:
                case 403:
                    message = $"HTTP {statusCode}: Authentication failed for {providerName}. Check your API key. {responseDetail}";
                    isNetworkLike = false;
                    break;
                case 408:
                    message = $"HTTP 408 Request Timeout: The request to {providerName} took too long. Try increasing the HTTP request timeout in SmartHopper settings. {responseDetail}";
                    isNetworkLike = true;
                    break;
                case 413:
                    message = $"HTTP 413 Payload Too Large: The request to {providerName} exceeds size limits. Try reducing input length or batch size. {responseDetail}";
                    isNetworkLike = false;
                    break;
                case 429:
                    message = $"HTTP 429 Too Many Requests: Rate limit exceeded for {providerName}. Please retry after a delay. {responseDetail}";
                    isNetworkLike = true;
                    break;
                case 500:
                    message = $"HTTP 500 Internal Server Error: {providerName} encountered an internal error. Retry after a brief delay. {responseDetail}";
                    isNetworkLike = true;
                    break;
                case 502:
                    message = $"HTTP 502 Bad Gateway: {providerName} gateway error. The upstream server returned an invalid response. {responseDetail}";
                    isNetworkLike = true;
                    break;
                case 503:
                    message = $"HTTP 503 Service Unavailable: The {providerName} API is at capacity. If using Flex tier, try again later or switch to Standard tier. {responseDetail}";
                    isNetworkLike = true;
                    break;
                case 504:
                    message = $"HTTP 504 Gateway Timeout: {providerName} upstream timeout. The server took too long to respond. Try increasing the HTTP request timeout in SmartHopper settings. {responseDetail}";
                    isNetworkLike = true;
                    break;
                default:
                    message = hasJsonErrorDetail
                        ? $"HTTP {statusCode} {reasonPhrase}: {jsonErrorDetail}"
                        : $"HTTP {statusCode} {reasonPhrase}: {content}";
                    // Treat any unspecified 5xx as network-like; everything else as provider error.
                    isNetworkLike = statusCode >= 500 && statusCode < 600;
                    break;
            }

            return (message, isNetworkLike);
        }

        /// <summary>
        /// Classifies an HTTP error, allowing a safe provider-owned message to replace the server details for HTTP 401 responses.
        /// </summary>
        /// <param name="statusCode">HTTP status code.</param>
        /// <param name="reasonPhrase">HTTP reason phrase or status enum name.</param>
        /// <param name="content">Raw response body for context.</param>
        /// <param name="provider">Provider whose compiled code may supply an authentication error message.</param>
        /// <returns>Tuple of (enriched message, isNetworkLike).</returns>
        public static (string Message, bool IsNetworkLike) ClassifyHttpError(int statusCode, string reasonPhrase, string content, IAIProvider? provider)
        {
            // The override is plain text from the provider's compiled code (never settings, server responses, GhJSON or extras).
            // It isn't clickable and, for HTTP 401, replaces rather than appends the server body, so a lookalike server can't inject sign-in instructions.
            if (statusCode == 401
                && TryGetSafeAuthenticationErrorMessage(provider?.AuthenticationErrorMessage, out var safeMessage))
            {
                return ($"HTTP {statusCode}: {safeMessage}", false);
            }

            return ClassifyHttpError(statusCode, reasonPhrase, content, provider?.Name ?? "provider");
        }

        /// <summary>Checks whether a provider-owned authentication error message is safe to display.</summary>
        internal static bool TryGetSafeAuthenticationErrorMessage(string? message, out string safeMessage)
        {
            safeMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            var trimmed = message.Trim();
            if (trimmed.Length < 1 || trimmed.Length > 300)
            {
                return false;
            }

            for (var index = 0; index < trimmed.Length; index++)
            {
                if (char.IsControl(trimmed[index])
                    || CharUnicodeInfo.GetUnicodeCategory(trimmed, index) == UnicodeCategory.Format)
                {
                    return false;
                }
            }

            string[] unsafeMarkers = { "://", "www.", "mailto:", "javascript:", "data:" };
            if (unsafeMarkers.Any(marker => trimmed.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                || Regex.IsMatch(trimmed, @"@\s*[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+", RegexOptions.CultureInvariant)
                || Regex.IsMatch(
                    trimmed,
                    @"(?<![\w@])[a-z0-9](?:[a-z0-9-]*[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]*[a-z0-9])?)*\.[a-z]{2,}(?![\w])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return false;
            }

            safeMessage = trimmed;
            return true;
        }

        private static bool TryGetJsonErrorDetail(string? content, out string detail)
        {
            detail = string.Empty;
            if (string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            JObject root;
            try
            {
                root = JObject.Parse(content);
            }
            catch (JsonException)
            {
                return false;
            }

            if (root["error"] is not JObject error
                || error["message"]?.Type != JTokenType.String)
            {
                return false;
            }

            detail = error["message"]!.Value<string>()!;
            var code = error["code"]?.Type == JTokenType.String
                ? error["code"]!.Value<string>()
                : error["type"]?.Type == JTokenType.String
                    ? error["type"]!.Value<string>()
                    : null;
            if (code != null)
            {
                detail += $" ({code})";
            }

            return true;
        }

        /// <summary>
        /// Lets providers inspect HTTP response headers on the non-streaming call path before the
        /// response is disposed. Implementations may attach messages to <paramref name="result"/>.
        /// </summary>
        /// <param name="response">The HTTP response; its headers are still readable.</param>
        /// <param name="result">The result produced for this call.</param>
        protected virtual void ProcessResponseHeaders(HttpResponseMessage response, AIReturn result)
        {
        }

        /// <summary>
        /// Makes an HTTP request to the specified endpoint with authentication.
        /// </summary>
        /// <param name="request">The request to make.</param>
        /// <param name="cancellationToken">The cancellation token to cancel operation.</param>
        /// <returns>The HTTP response content as a type T.</returns>
        private async Task<IAIReturn> CallApi(AIRequestCall request, CancellationToken cancellationToken = default)
        {
            string endpoint = request.Endpoint;
            string httpMethod = request.HttpMethod;
            string authentication = request.Authentication;

            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new ArgumentException("Endpoint cannot be null or empty", nameof(endpoint));
            }

            // Determine the full URL using centralized normalization
            Uri fullUri = this.BuildFullUrl(endpoint);

            Logger.For<AIProvider>().Trace($"[{this.Name}] Call - Method: {httpMethod.ToUpper(CultureInfo.InvariantCulture)}, URL: {fullUri}");

            // Resolve and clamp the timeout so all layers share the same bounds.
            int seconds = request?.TimeoutSeconds ?? TimeoutDefaults.DefaultTimeoutSeconds;
            seconds = Math.Max(TimeoutDefaults.MinTimeoutSeconds, Math.Min(seconds, TimeoutDefaults.MaxTimeoutSeconds));

            using (var httpClient = this.CreateHttpClient(TimeSpan.FromSeconds(seconds)))
            {
                // Set up authentication from request
                var auth = authentication?.Trim().ToLowerInvariant();

                // Centralized credential handling: providers resolve secrets just-in-time
                // instead of carrying them on the request object.
                var apiKey = request == null ? this.GetApiKey() : this.GetRequestCredential(request);

                if (string.IsNullOrWhiteSpace(auth) || auth == "none")
                {
                    // no auth
                }
                else if (auth == "bearer")
                {
                    if (string.IsNullOrWhiteSpace(apiKey))
                    {
                        throw new InvalidOperationException($"{this.Name} API key is not configured or is invalid.");
                    }

                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                }
                else if (auth == "x-api-key")
                {
                    if (string.IsNullOrWhiteSpace(apiKey))
                    {
                        throw new InvalidOperationException($"{this.Name} API key is not configured or is invalid.");
                    }

                    httpClient.DefaultRequestHeaders.Remove("x-api-key");
                    httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-api-key", apiKey);
                }
                else if (auth == "x-goog-api-key")
                {
                    if (string.IsNullOrWhiteSpace(apiKey))
                    {
                        throw new InvalidOperationException($"{this.Name} API key is not configured or is invalid.");
                    }

                    httpClient.DefaultRequestHeaders.Remove("x-goog-api-key");
                    httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-goog-api-key", apiKey);
                }
                else
                {
                    throw new NotSupportedException($"Authentication method '{authentication}' is not supported. Supported: 'none', 'bearer', 'x-api-key', 'x-goog-api-key'.");
                }

                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                // Apply additional request-scoped headers via shared helper.
                // Reserved headers are applied internally via authentication helpers: 'Authorization', 'x-api-key'.
                HttpHeadersHelper.ApplyExtraHeaders(httpClient, request.Headers);

                HttpResponseMessage response = null;
                try
                {
                    Task<HttpResponseMessage> SendAsync(AIRequestCall requestToSend)
                    {
                        switch (httpMethod.ToUpper(CultureInfo.InvariantCulture))
                        {
                            case "GET":
                                return httpClient.GetAsync(fullUri, cancellationToken);
                            case "POST":
                                return httpClient.PostAsync(fullUri, this.BuildRequestContent(requestToSend), cancellationToken);
                            case "DELETE":
                                return httpClient.DeleteAsync(fullUri, cancellationToken);
                            case "PATCH":
                                return httpClient.PatchAsync(fullUri, this.BuildRequestContent(requestToSend), cancellationToken);
                            default:
                                throw new NotSupportedException($"HTTP method '{httpMethod}' is not supported. Supported methods: GET, POST, DELETE, PATCH");
                        }
                    }

                    response = await SendAsync(request).ConfigureAwait(false);

                    // When a bearer credential is rejected, providers may offer an alternate
                    // credential for exactly one retry (for example a sign-in token followed
                    // by a direct API key).
                    if (!response.IsSuccessStatusCode
                        && string.Equals(auth, "bearer", StringComparison.Ordinal)
                        && ((int)response.StatusCode == 401 || (int)response.StatusCode == 403))
                    {
                        var fallbackCredential = this.GetAuthFallbackCredential(request);
                        if (!string.IsNullOrWhiteSpace(fallbackCredential) && !string.Equals(fallbackCredential, apiKey, StringComparison.Ordinal))
                        {
                            Debug.WriteLine($"[{this.Name}] Call - Primary credential rejected ({(int)response.StatusCode}); retrying once with the fallback credential");
                            response.Dispose();
                            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fallbackCredential);
                            response = await SendAsync(this.CreateAuthFallbackRequest(request)).ConfigureAwait(false);
                        }
                    }

                    // Detect binary audio payloads (e.g. /audio/speech returning audio/mpeg) before
                    // materializing the body as a string; binary payloads would fail JSON parsing.
                    bool isBinaryAudio = response.IsSuccessStatusCode && IsBinaryAudioResponse(request, response);

                    var content = isBinaryAudio
                        ? null
                        : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    Logger.For<AIProvider>().Trace($"[{this.Name}] Call - Response status: {response.StatusCode}");

                    if (!response.IsSuccessStatusCode)
                    {
                        Logger.For<AIProvider>().Warning($"[{this.Name}] Call - Error response: {content}");

                        // Create AIReturn with structured error instead of throwing
                        var errorReturn = new AIReturn();
                        var (errorMessage, isNetworkLike) = ClassifyHttpError((int)response.StatusCode, response.StatusCode.ToString(), content, this);

                        if (isNetworkLike)
                        {
                            errorReturn.CreateNetworkError(errorMessage, request);
                        }
                        else
                        {
                            errorReturn.CreateProviderError(errorMessage, request);
                        }

                        errorReturn.Status = AICallStatus.Finished;
                        this.ProcessResponseHeaders(response, errorReturn);

                        return errorReturn;
                    }

                    // Prepare the AIReturn
                    JObject rawJObject;
                    if (isBinaryAudio)
                    {
                        // Normalize the binary audio payload into a JSON envelope
                        // ({ "audio_data": base64, "mime_type": ... }) so provider Decode()
                        // implementations can surface it as an AIInteractionAudio.
                        var audioBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                        var audioMimeType = response.Content?.Headers?.ContentType?.MediaType;
                        rawJObject = new JObject
                        {
                            ["audio_data"] = Convert.ToBase64String(audioBytes ?? Array.Empty<byte>()),
                            ["mime_type"] = string.IsNullOrWhiteSpace(audioMimeType) ? "audio/mpeg" : audioMimeType,
                        };
                        Logger.For<AIProvider>().Trace($"[{this.Name}] Call - Normalized binary audio response: {audioBytes?.Length ?? 0} bytes ({audioMimeType ?? "audio/mpeg"})");
                    }
                    else
                    {
                        try
                        {
                            rawJObject = JObject.Parse(content);
                        }
                        catch (Exception ex)
                        {
                            Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Call - Failed to parse JSON response: {ex.Message}");

                            // Provide a more useful error when the API returns non-JSON content (e.g., HTML error pages)
                            var preview = content?.Length > 200 ? content.Substring(0, 200) + "..." : content;
                            if (!string.IsNullOrEmpty(content) && content.TrimStart().StartsWith("<", StringComparison.Ordinal))
                            {
                                throw new Exception(
                                    $"The {this.Name} API returned an HTML response instead of JSON. " +
                                    $"This usually indicates a server error, proxy issue, or Cloudflare challenge. " +
                                    $"Response preview: {preview}");
                            }

                            throw new Exception(
                                $"The {this.Name} API returned invalid JSON. Response preview: {preview}", ex);
                        }
                    }

                    var aiReturn = new AIReturn();
                    aiReturn.CreateSuccess(
                        raw: rawJObject,
                        request: request);

                    this.ProcessResponseHeaders(response, aiReturn);

                    return aiReturn;
                }
                catch (TaskCanceledException ex)
                {
                    // Caller-initiated cancellation must propagate so callers can tell an
                    // aborted request apart from a genuine server/HTTP timeout.
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw new OperationCanceledException("The request was cancelled by the caller.", ex, cancellationToken);
                    }

                    Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Call - TaskCanceledException (Timeout): {ex.Message}");
                    var errorReturn = new AIReturn();
                    errorReturn.CreateProviderError($"HTTP Request Timeout: The request to {this.Name} took too long (exceeded {request?.TimeoutSeconds ?? 600} seconds). Try increasing the HTTP timeout in Settings.", request);
                    errorReturn.Status = AICallStatus.Finished;
                    return errorReturn;
                }
                catch (Exception ex)
                {
                    Logger.For<AIProvider>().Exception(ex, $"[{this.Name}] Call - Exception: {ex.Message}");
                    throw new Exception($"Error calling {this.Name} API: {ex.Message}", ex);
                }
                finally
                {
                    response?.Dispose();
                }
            }
        }

        /// <summary>
        /// Executes the request through the provider's streaming adapter and returns the
        /// last delta as the aggregated result. Used when a request declares
        /// <see cref="AIRequestBase.WantsStreaming"/> inside the <see cref="Call"/> pipeline.
        /// </summary>
        /// <param name="request">The prepared request to execute.</param>
        /// <param name="adapter">The provider's streaming adapter.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The final aggregated <see cref="AIReturn"/>.</returns>
        private async Task<IAIReturn> CallApiStreaming(AIRequestCall request, IStreamingAdapter adapter, CancellationToken cancellationToken)
        {
            var finalReturn = new AIReturn();
            var streamingOptions = new StreamingOptions
            {
                CoalesceTokens = true,
                CoalesceDelayMs = 40,
                PreferredChunkSize = 24,
            };

            try
            {
                await foreach (var delta in adapter.StreamAsync(request, streamingOptions, cancellationToken).ConfigureAwait(false))
                {
                    if (delta == null)
                    {
                        continue;
                    }

                    // Keep the latest cumulative delta: adapters emit progressively aggregated
                    // snapshots, so the last one carries the complete reply. Breaking on the
                    // first non-empty text interaction would truncate the response.
                    finalReturn = delta;
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"[{this.Name}] Call - Streaming cancelled");
                finalReturn.CreateProviderError("Streaming cancelled", request);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{this.Name}] Call - Streaming failed: {ex.Message}");
                finalReturn.CreateProviderError($"Streaming failed: {ex.Message}", request);
            }

            return finalReturn;
        }

        /// <summary>
        /// Builds the HTTP request content sent by <c>CallApi</c>. The default implementation
        /// wraps the provider-encoded body (<see cref="AIRequestCall.EncodedRequestBody"/>) in a
        /// <see cref="StringContent"/> using <see cref="AIRequestCall.ContentType"/>.
        /// Override in derived providers to send non-JSON payloads such as
        /// <c>multipart/form-data</c> file uploads (e.g. transcription endpoints).
        /// </summary>
        /// <param name="request">The prepared request being executed.</param>
        /// <returns>The HTTP content to send, or <c>null</c> for a bodiless request.</returns>
        protected virtual HttpContent? BuildRequestContent(AIRequestCall request)
        {
            var requestBody = request?.EncodedRequestBody;
            return !string.IsNullOrEmpty(requestBody)
                ? new StringContent(requestBody, Encoding.UTF8, request?.ContentType)
                : null;
        }

        /// <summary>
        /// Determines whether a successful HTTP response carries raw binary audio rather
        /// than JSON. Dedicated speech endpoints (e.g. <c>/audio/speech</c>) return audio
        /// bytes with an <c>audio/*</c> media type; some deployments may omit or misreport
        /// the content type, so the speech endpoint alone also marks the response as audio
        /// when the media type is absent or non-textual.
        /// </summary>
        /// <param name="request">The executed request.</param>
        /// <param name="response">The successful HTTP response.</param>
        /// <returns><c>true</c> when the response body should be treated as binary audio.</returns>
        private static bool IsBinaryAudioResponse(AIRequestCall request, HttpResponseMessage response)
        {
            var mediaType = response?.Content?.Headers?.ContentType?.MediaType;
            if (!string.IsNullOrWhiteSpace(mediaType) &&
                mediaType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (request?.Endpoint?.Contains("/audio/speech", StringComparison.OrdinalIgnoreCase) == true &&
                (string.IsNullOrWhiteSpace(mediaType) ||
                 (!mediaType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) &&
                  !mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the cached streaming adapter for this provider.
        /// Override <see cref="CreateStreamingAdapter"/> in derived classes to provide a streaming adapter.
        /// </summary>
        /// <returns>The cached streaming adapter, or null if the provider doesn't support streaming.</returns>
        public IStreamingAdapter GetStreamingAdapter()
        {
            if (!this._streamingAdapterProbed)
            {
                this._cachedStreamingAdapter = this.CreateStreamingAdapter();
                this._streamingAdapterProbed = true;
                Logger.For<AIProvider>().Trace(this._cachedStreamingAdapter != null
                    ? $"[{this.Name}] Streaming adapter cached"
                    : $"[{this.Name}] No streaming adapter available");
            }

            return this._cachedStreamingAdapter;
        }

        /// <summary>
        /// Creates a streaming adapter for this provider. Override in derived classes to enable streaming.
        /// </summary>
        /// <returns>An <see cref="IStreamingAdapter"/> instance, or null if streaming is not supported.</returns>
        protected virtual IStreamingAdapter CreateStreamingAdapter()
        {
            return null;
        }

        /// <summary>
        /// Builds a full URL by combining the default server URL with the specified endpoint.
        /// </summary>
        /// <param name="endpoint">The endpoint path to append to the base URL.</param>
        /// <returns>A complete URI combining the default server URL with the endpoint.</returns>
        public virtual Uri BuildFullUrl(string endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new ArgumentException("Endpoint cannot be null or empty", nameof(endpoint));
            }

            if (this.DefaultServerUrl == null)
            {
                throw new InvalidOperationException("DefaultServerUrl is not set");
            }

            // Combine base URL with endpoint
            return new Uri(this.DefaultServerUrl, endpoint.TrimStart('/'));
        }

        /// <summary>
        /// Resets the provider's cached settings, completely replacing them with the specified settings.
        /// </summary>
        /// <param name="settings">The decrypted settings to use.</param>
        /// <remarks>
        /// This method completely replaces the cached settings. Use RefreshCachedSettings if you want to merge settings instead.
        /// </remarks>
        private void ResetCachedSettings(Dictionary<string, object> settings)
        {
            lock (this._settingsLock)
            {
                this._injectedSettings = settings ?? new Dictionary<string, object>();
            }
        }

        /// <inheritdoc/>
        public virtual IEnumerable<AIExtraDescriptor> GetExtraDescriptors()
        {
            return Array.Empty<AIExtraDescriptor>();
        }
    }
}
