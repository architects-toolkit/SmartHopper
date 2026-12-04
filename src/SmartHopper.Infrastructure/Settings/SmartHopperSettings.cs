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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using SmartHopper.Infrastructure.AIProviders;
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Hosting;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Settings;
namespace SmartHopper.Infrastructure.Settings
{
    /// <summary>
    /// Application-wide settings for SmartHopper, including provider configuration,
    /// trust lists, UI options, and secure storage of secrets.
    /// </summary>
    public class SmartHopperSettings
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Grasshopper",
            "SmartHopper.json");

        // Prefix for the current OS secure store encrypted format (AES-256-GCM).
        private const string SecurePrefix = "SH04:";

        // Legacy prefixes used by earlier releases (AES-256-CBC). Still accepted on decrypt for
        // backward compatibility; stored values are re-encrypted to the current format on startup.
        private const string LegacyCbcSecurePrefix = "SH03:";
        private const string LegacySecurePrefix = "SH02:";

        // AES-GCM envelope layout: [nonce][tag][ciphertext].
        private const int GcmNonceSize = 12;
        private const int GcmTagSize = 16;

        /// <summary>
        /// Determines whether a provider setting must be treated as secret. OAuth token keys
        /// are included independent of descriptor availability so a missing provider or an
        /// incomplete descriptor list can never downgrade tokens to plaintext persistence.
        /// </summary>
        private static bool IsSecretProviderSetting(string settingName, SettingDescriptor? descriptor)
        {
            return descriptor?.IsSecret == true
                || settingName.EndsWith("AccessToken", StringComparison.OrdinalIgnoreCase)
                || settingName.EndsWith("RefreshToken", StringComparison.OrdinalIgnoreCase)
                || settingName.EndsWith("IdToken", StringComparison.OrdinalIgnoreCase);
        }

        // Recursion guard to prevent infinite loops during settings access
        [ThreadStatic]
        private static HashSet<string> _currentlyGettingSettings;

        // Per-provider descriptor-construction guard. Descriptor factories are required
        // to be pure metadata builders; a factory that nevertheless reads live state can
        // re-enter GetSetting -> GetProviderDescriptors through rotating setting keys, which
        // the per-key guard above cannot see. While a provider's descriptors are being
        // built on this thread, nested enumerations return an empty set so the cycle is
        // bounded: inner reads resolve stored values without descriptor metadata.
        [ThreadStatic]
        private static HashSet<string> _currentlyBuildingDescriptors;

        // Serializes access to ProviderSettings. Provider background workers write settings
        // (OAuth grants, connection status) while UI threads read them, so the plain
        // Dictionary must never be read or enumerated while another thread mutates it.
        // The lock is only held for the dictionary operation itself, never across calls
        // into providers or descriptors.
        private readonly object _providerSettingsLock = new object();

        // Serializes full-file saves across every SmartHopperSettings instance. Without this,
        // two callers can snapshot in one order and write in the opposite order, leaving an
        // older settings JSON as the final contents of the shared settings file.
        private static readonly object SettingsFileSaveLock = new object();

        /// <summary>
        /// Gets or sets the persisted provider settings dictionary keyed by provider name, then setting name.
        /// </summary>
        [JsonProperty]
        internal Dictionary<string, Dictionary<string, object>> ProviderSettings { get; set; }

        [JsonIgnore]
        internal Func<string, IEnumerable<SettingDescriptor>> DescriptorSource { get; set; } =
            providerName => ProviderManager.Instance.GetProviderSettings(providerName)?.GetSettingDescriptors()
                ?? Enumerable.Empty<SettingDescriptor>();

        [JsonIgnore]
        internal Func<byte[]?> EncryptionKeySource { get; set; } = GetOrCreateEncryptionKey;

        /// <summary>
        /// Gets or sets the debounce time in milliseconds used for UI/state transitions.
        /// </summary>
        [JsonProperty]
        public int DebounceTime { get; set; }

        /// <summary>Gets or sets the maximum decompressed external-source download size in MiB.</summary>
        [JsonProperty]
        public int ExternalDownloadLimitMiB { get; set; } = 16;

        /// <summary>Gets or sets the maximum accepted age in days of a remote catalogue's <c>published_at</c>; 0 disables the freshness check.</summary>
        [JsonProperty]
        public int CatalogueMaxAgeDays { get; set; } = 30;

        /// <summary>
        /// Gets or sets the default AI provider name to use when none is specified.
        /// </summary>
        [JsonProperty]
        public string DefaultAIProvider { get; set; }

        /// <summary>
        /// Gets or sets the trust list of discovered providers by name (true = trusted/enabled).
        /// </summary>
        [JsonProperty]
        public Dictionary<string, bool> TrustedProviders { get; set; }

        /// <summary>
        /// Gets or sets the verification snapshot per trusted provider — the bytes consented
        /// to and whether consent followed a catalogue match. A trusted file that no longer
        /// matches its record falls back to verification before it may load again.
        /// </summary>
        [JsonProperty]
        public Dictionary<string, ProviderTrustRecord> ProviderTrustRecords { get; set; } = new();

        /// <summary>
        /// Gets or sets the provider integrity check mode for verification.
        /// Controls how provider DLL hash verification failures are handled.
        /// Default is Hard (block altered and unknown providers, permissive
        /// when hash servers are offline).
        /// </summary>
        [JsonProperty]
        public ProviderIntegrityCheckMode ProviderIntegrityCheckMode
        {
            get => this._providerIntegrityCheckMode;
            set
            {
                if (this._providerIntegrityCheckMode == value)
                {
                    return;
                }

                this._providerIntegrityCheckMode = value;

                // Cached trust verdicts embed the effective mode; drop them so the
                // next evaluation observes the new configuration.
                ProviderSdk.AICall.Validation.ProviderTrustPolicy.InvalidateCache();
            }
        }

        private ProviderIntegrityCheckMode _providerIntegrityCheckMode;

        /// <summary>
        /// Gets the effective provider integrity check mode, accounting for DEBUG builds.
        /// In DEBUG builds, this always returns Soft mode to allow local development.
        /// In RELEASE builds, this returns the configured mode from settings.
        /// </summary>
        [JsonIgnore]
        public ProviderIntegrityCheckMode EffectiveProviderIntegrityCheckMode
        {
            get
            {
#if DEBUG
                Logger.For<SmartHopperSettings>().Trace("[SmartHopperSettings] DEBUG build: forcing soft integrity check mode");
                return ProviderIntegrityCheckMode.Soft;
#else
                return this.ProviderIntegrityCheckMode;
#endif
            }
        }

        /// <summary>
        /// Gets or sets the minimum interval in seconds between batch status poll requests.
        /// Applies to all providers that support batch processing.
        /// Default is 20 seconds; minimum enforced is 10 seconds.
        /// </summary>
        [JsonProperty]
        public int BatchPollIntervalSeconds { get; set; } = 20;

        /// <summary>
        /// Gets or sets settings related to the SmartHopper assistant features.
        /// </summary>
        [JsonProperty(nameof(SmartHopperAssistant))]
        public SmartHopperAssistantSettings SmartHopperAssistant { get; set; }

        /// <summary>
        /// Gets or sets the global modality fallback mode.
        /// Controls whether and how modality fallback is applied when a provider/model
        /// does not support a required input capability.
        /// </summary>
        [JsonProperty]
        public AICall.Fallback.ModalityFallbackMode ModalityFallback { get; set; } = AICall.Fallback.ModalityFallbackMode.Disabled;

        /// <summary>
        /// Gets or sets pinned provider/model overrides for specific modality fallback conversions.
        /// Keyed by IModalityFallback.Name (e.g. "ImageToText", "AudioToText").
        /// Null or missing entries use automatic selection per ModalityFallbackMode logic.
        /// </summary>
        [JsonProperty]
        public Dictionary<string, AICall.Fallback.FallbackProviderPin> FallbackProviderPins { get; set; } = new();

        /// <summary>
        /// Gets or sets whether log entries are echoed to Rhino's command-line output.
        /// </summary>
        [JsonProperty]
        public bool LiveOutputEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the minimum level echoed to the live output.
        /// </summary>
        [JsonProperty]
        public SmartHopper.ProviderSdk.Logging.ProviderLogLevel LiveOutputLevel { get; set; } = SmartHopper.ProviderSdk.Logging.ProviderLogLevel.Error;

        /// <summary>
        /// Gets or sets whether log entries are written to the rolling log file.
        /// </summary>
        [JsonProperty]
        public bool LogFileEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the minimum level written to the log file.
        /// </summary>
        [JsonProperty]
        public SmartHopper.ProviderSdk.Logging.ProviderLogLevel LogFileLevel { get; set; } = SmartHopper.ProviderSdk.Logging.ProviderLogLevel.Trace;

        /// <summary>
        /// Gets or sets how many days log files are retained before deletion.
        /// </summary>
        [JsonProperty]
        public int LogRetentionDays { get; set; } = 3;

        /// <summary>
        /// Raised after settings are successfully saved to disk and providers refreshed.
        /// Subscribers can react to settings updates (e.g., UI toggles).
        /// </summary>
        public event EventHandler? SettingsSaved;

        private static SmartHopperSettings? instance;

        /// <summary>
        /// Gets the singleton instance of <see cref="SmartHopperSettings"/> loaded from disk on first access.
        /// </summary>
        public static SmartHopperSettings Instance => instance ??= Load();

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartHopperSettings"/> class with default values.
        /// </summary>
        public SmartHopperSettings()
        {
            this.ProviderSettings = new Dictionary<string, Dictionary<string, object>>();
            this.DebounceTime = 1000;
            this.DefaultAIProvider = string.Empty;
            this.TrustedProviders = new Dictionary<string, bool>();
            this.ProviderIntegrityCheckMode = ProviderIntegrityCheckMode.Hard; // Default to hard verification
            this.SmartHopperAssistant = new SmartHopperAssistantSettings();
        }

        /// <summary>
        /// Gets a setting for the specified provider.
        /// </summary>
        /// <param name="providerName">The name of the provider.</param>
        /// <param name="settingName">The name of the setting.</param>
        /// <returns>The setting value, or null if not found.</returns>
        internal object? GetSetting(string providerName, string settingName)
        {
            // Initialize recursion guard if needed
            if (_currentlyGettingSettings == null)
                _currentlyGettingSettings = new HashSet<string>();

            var settingKey = $"{providerName}.{settingName}";

            // Check for recursion
            if (_currentlyGettingSettings.Contains(settingKey))
            {
                Logger.For<SmartHopperSettings>().Trace($"[Settings] Recursion detected for {settingKey}, returning null to break cycle");
                return null;
            }

            try
            {
                _currentlyGettingSettings.Add(settingKey);

                object value = null;
                var found = false;
                lock (this._providerSettingsLock)
                {
                    if (this.ProviderSettings.TryGetValue(providerName, out var settings) &&
                        settings.TryGetValue(settingName, out value))
                    {
                        found = true;
                    }
                }

                if (found)
                {
                    var descriptors = this.GetProviderDescriptors(providerName);
                    var descriptor = descriptors.FirstOrDefault(d => d.Name == settingName);

                    if (IsSecretProviderSetting(settingName, descriptor) && value != null)
                    {
                        var encrypted = value.ToString();
                        if (string.IsNullOrEmpty(encrypted))
                        {
                            return null;
                        }

                        Logger.For<SmartHopperSettings>().Trace($"[Settings] Found {providerName}.{settingName} in storage (secret)");
                        return this.Decrypt(encrypted);
                    }

                    var canonicalValue = CanonicalizeValue(value, descriptor);
                    Logger.For<SmartHopperSettings>().Trace($"[Settings] Found {providerName}.{settingName} in storage = {canonicalValue}");
                    return canonicalValue;
                }

                // If setting doesn't exist, try to get default value from descriptor
                var allDescriptors = this.GetProviderDescriptors(providerName);
                var missingDescriptor = allDescriptors.FirstOrDefault(d => d.Name == settingName);

                if (missingDescriptor?.DefaultValue != null)
                {
                    Logger.For<SmartHopperSettings>().Trace($"[Settings] Using default for {providerName}.{settingName} = {(IsSecretProviderSetting(settingName, missingDescriptor) ? "<secret>" : missingDescriptor.DefaultValue)}");
                    return missingDescriptor.DefaultValue;
                }

                Logger.For<SmartHopperSettings>().Trace($"[Settings] No value or default found for {providerName}.{settingName}");
                return null;
            }
            finally
            {
                _currentlyGettingSettings.Remove(settingKey);
            }
        }

        /// <summary>
        /// Sets a setting for the specified provider.
        /// </summary>
        /// <param name="providerName">The name of the provider.</param>
        /// <param name="settingName">The name of the setting.</param>
        /// <param name="value">The setting value.</param>
        internal void SetSetting(string providerName, string settingName, object value)
        {
            var descriptors = this.GetProviderDescriptors(providerName);
            var descriptor = descriptors.FirstOrDefault(d => d.Name == settingName);

            object? storedValue = value;
            var remove = false;

            if (IsSecretProviderSetting(settingName, descriptor) && value != null)
            {
                var secret = value.ToString();
                if (string.IsNullOrEmpty(secret))
                {
                    remove = true;
                }
                else
                {
                    Logger.For<SmartHopperSettings>().Trace($"[Settings] Storing encrypted secret for {providerName}.{settingName}");
                    try
                    {
                        storedValue = this.Encrypt(secret);
                    }
                    catch (Exception ex)
                    {
                        // Broad catch is intentional: any encryption failure must not leave the secret in plaintext.
                        Logger.For<SmartHopperSettings>().Exception(ex, $"[Settings] Refusing to store secret for {providerName}.{settingName}: {ex.Message}");
                        remove = true;
                    }
                }
            }
            else
            {
                storedValue = CanonicalizeValue(value, descriptor);
                Logger.For<SmartHopperSettings>().Trace($"[Settings] Storing value for {providerName}.{settingName} = {storedValue}");
            }

            lock (this._providerSettingsLock)
            {
                if (!this.ProviderSettings.TryGetValue(providerName, out Dictionary<string, object>? settingsValue))
                {
                    settingsValue = new Dictionary<string, object>();
                    this.ProviderSettings[providerName] = settingsValue;
                }

                if (remove)
                {
                    settingsValue.Remove(settingName);
                }
                else
                {
                    settingsValue[settingName] = storedValue!;
                }
            }
        }

        internal void ApplyProviderSettingUpdates(string providerName, IReadOnlyDictionary<string, object> updates)
        {
            var descriptors = this.GetProviderDescriptors(providerName);

            foreach (var setting in updates)
            {
                var descriptor = descriptors.FirstOrDefault(d => d.Name == setting.Key);
                var isSecret = IsSecretProviderSetting(setting.Key, descriptor);

                if (string.IsNullOrWhiteSpace(setting.Value?.ToString()))
                {
                    Logger.For<SmartHopperSettings>().Trace($"[ProviderManager] Removing {providerName}.{setting.Key}");
                    this.RemoveSetting(providerName, setting.Key);
                }
                else
                {
                    Logger.For<SmartHopperSettings>().Trace($"[ProviderManager] Updating {providerName}.{setting.Key} = {(isSecret ? "<secret>" : setting.Value)}");
                    this.SetSetting(providerName, setting.Key, setting.Value);
                }
            }
        }

        /// <summary>
        /// Removes a setting for the specified provider.
        /// </summary>
        /// <param name="providerName">The name of the provider.</param>
        /// <param name="settingName">The name of the setting.</param>
        internal void RemoveSetting(string providerName, string settingName)
        {
            lock (this._providerSettingsLock)
            {
                if (this.ProviderSettings.TryGetValue(providerName, out var settings))
                {
                    settings.Remove(settingName);
                }
            }
        }

        /// <summary>
        /// Retrieves all decrypted settings for the specified provider.
        /// </summary>
        /// <param name="providerName">The name of the provider.</param>
        /// <returns>Dictionary of setting names and their values.</returns>
        public Dictionary<string, object> GetProviderSettings(string providerName)
        {
            var settingsDict = new Dictionary<string, object>();
            var descriptors = this.GetProviderDescriptors(providerName);
            foreach (var descriptor in descriptors)
            {
                var value = this.GetSetting(providerName, descriptor.Name);
                if (value != null)
                {
                    settingsDict[descriptor.Name] = value;
                }
            }

            return settingsDict;
        }

        /// <summary>
        /// Checks the integrity of the settings.
        /// </summary>
        /// <returns>True if all settings are valid, false otherwise.</returns>
        internal bool IntegrityCheck()
        {
            // Skip integrity check if no providers loaded yet
            var providers = ProviderManager.Instance.GetProviders(includeUntrusted: true);
            if (providers == null || !providers.Any())
            {
                Logger.For<SmartHopperSettings>().Warning("[Settings] Skipping integrity check: no providers loaded yet.");
                return true;
            }

            bool isValid = true;
            var invalidSettings = new List<(string Provider, string Setting)>();
            List<string> providerNames;
            lock (this._providerSettingsLock)
            {
                providerNames = this.ProviderSettings.Keys.ToList();
            }

            foreach (var provider in providerNames)
            {
                var descriptors = this.GetProviderDescriptors(provider);
                if (descriptors == null || !descriptors.Any())
                {
                    continue;
                }

                // Check for unknown settings
                var knownSettingNames = descriptors.Select(d => d.Name).ToList();
                List<string> storedKeys;
                lock (this._providerSettingsLock)
                {
                    storedKeys = this.ProviderSettings[provider].Keys.ToList();
                }

                var unknownSettings = storedKeys
                    .Where(key => !knownSettingNames.Contains(key))
                    .ToList();

                foreach (var unknown in unknownSettings)
                {
                    Logger.For<SmartHopperSettings>().Trace($"Unknown setting found for provider {provider}: {unknown}");
                    invalidSettings.Add((provider, unknown));
                    isValid = false;
                }
            }

            // Log all invalid settings
            if (invalidSettings.Count > 0)
            {
                Logger.For<SmartHopperSettings>().Warning($"Found {invalidSettings.Count} invalid settings:");
                foreach (var (provider, setting) in invalidSettings)
                {
                    Logger.For<SmartHopperSettings>().Trace($"  - {provider}.{setting}");
                }
            }

            return isValid;
        }

        /// <summary>
        /// Refreshes all providers with their current settings.
        /// </summary>
        internal void RefreshProvidersLocalStorage()
        {
            try
            {
                Logger.For<SmartHopperSettings>().Trace("Refreshing providers with settings from local storage");

                // Check that the ProviderManager instance exists first
                if (ProviderManager.Instance == null)
                {
                    Logger.For<SmartHopperSettings>().Warning("Cannot refresh providers: ProviderManager.Instance is null");
                    return;
                }

                // Get providers safely, avoiding potential circular initialization
                var providers = ProviderManager.Instance.GetProviders(includeUntrusted: true);
                if (providers == null)
                {
                    Logger.For<SmartHopperSettings>().Trace("No providers available to refresh");
                    return;
                }

                // Ensure ALL providers have their settings UI registered before refreshing.
                // This avoids triggering lazy defaults while providers are still initializing.
                var notReady = providers
                    .Where(p => ProviderManager.Instance.GetProviderSettings(p.Name) == null)
                    .Select(p => p.Name)
                    .ToList();
                if (notReady.Count > 0)
                {
                    Logger.For<SmartHopperSettings>().Warning($"[Settings] Skipping provider refresh: settings UI not registered for: {string.Join(", ", notReady)}");
                    return;
                }

                // Refresh provider settings
                foreach (var provider in providers)
                {
                    try
                    {
                        var providerSettings = new Dictionary<string, object>();

                        // Get descriptors for this provider
                        var descriptors = provider.GetSettingDescriptors();

                        // For each descriptor, get the setting value
                        foreach (var descriptor in descriptors)
                        {
                            var value = this.GetSetting(provider.Name, descriptor.Name);
                            if (value != null)
                            {
                                providerSettings[descriptor.Name] = value;
                                bool hasStorage;
                                lock (this._providerSettingsLock)
                                {
                                    hasStorage = this.ProviderSettings
                                        .TryGetValue(provider.Name, out var storedSettings)
                                        && storedSettings != null
                                        && storedSettings.ContainsKey(descriptor.Name);
                                }

                                string sourceInfo = hasStorage
                                    ? "(from storage)"
                                    : "(from default)";

                                Logger.For<SmartHopperSettings>().Trace($"Setting {provider.Name}.{descriptor.Name} = " +
                                    $"{(IsSecretProviderSetting(descriptor.Name, descriptor) ? "<secret>" : value)} {sourceInfo}");
                            }
                        }

                        // Initialize the provider with the settings
                        Logger.For<SmartHopperSettings>().Trace($"Initializing provider {provider.Name} with {providerSettings.Count} settings");
                        provider.RefreshCachedSettings(providerSettings);
                    }
                    catch (Exception ex)
                    {
                        Logger.For<SmartHopperSettings>().Exception(ex, $"Error refreshing provider {provider.Name}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"Error refreshing provider settings: {ex.Message}");
            }
        }

        /// <summary>
        /// Converts a persisted provider setting to the type declared by its descriptor.
        /// Persisted settings are an invariant-culture data contract: legacy floating-point
        /// representations of integer values must not be reinterpreted using the user's locale.
        /// Invalid or non-canonical values are returned unchanged so validation can report them.
        /// </summary>
        /// <param name="value">The stored or incoming value.</param>
        /// <param name="descriptor">The descriptor declaring the setting type.</param>
        /// <returns>The canonical typed value, or the original value when conversion is impossible.</returns>
        private static object? CanonicalizeValue(object? value, SettingDescriptor? descriptor)
        {
            if (value == null || descriptor?.Type == null || descriptor.Type.IsInstanceOfType(value))
            {
                return value;
            }

            if (descriptor.Type == typeof(int) && TryConvertToInt32(value, out var intValue))
            {
                return intValue;
            }

            if (descriptor.Type == typeof(double) && TryConvertToDouble(value, out var doubleValue))
            {
                return doubleValue;
            }

            if (descriptor.Type == typeof(bool))
            {
                if (value is string boolText && bool.TryParse(boolText, out var boolValue))
                {
                    return boolValue;
                }
            }

            if (descriptor.Type == typeof(string))
            {
                return value.ToString();
            }

            return value;
        }

        /// <summary>
        /// Converts a value to an integer when it is numerically integral and in range.
        /// Strings use invariant culture because they belong to the persisted JSON contract.
        /// </summary>
        private static bool TryConvertToInt32(object value, out int result)
        {
            result = 0;
            switch (value)
            {
                case int intValue:
                    result = intValue;
                    return true;
                case long longValue when longValue >= int.MinValue && longValue <= int.MaxValue:
                    result = (int)longValue;
                    return true;
                case double doubleValue when IsIntegralInt32(doubleValue):
                    result = (int)doubleValue;
                    return true;
                case float floatValue when IsIntegralInt32(floatValue):
                    result = (int)floatValue;
                    return true;
                case decimal decimalValue when decimalValue == Math.Truncate(decimalValue) && decimalValue >= int.MinValue && decimalValue <= int.MaxValue:
                    result = (int)decimalValue;
                    return true;
                case string text:
                    if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedInt))
                    {
                        result = parsedInt;
                        return true;
                    }

                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedDouble) && IsIntegralInt32(parsedDouble))
                    {
                        result = (int)parsedDouble;
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Converts a value to a double using invariant-culture parsing for strings.
        /// </summary>
        private static bool TryConvertToDouble(object value, out double result)
        {
            result = 0;
            if (value is string text)
            {
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
            }

            try
            {
                result = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return !double.IsNaN(result) && !double.IsInfinity(result);
            }
            catch (Exception ex) when (ex is InvalidCastException || ex is FormatException || ex is OverflowException)
            {
                return false;
            }
        }

        /// <summary>
        /// Returns whether a floating-point value is finite, integral, and representable as an integer.
        /// </summary>
        private static bool IsIntegralInt32(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Truncate(value) == value && value >= int.MinValue && value <= int.MaxValue;
        }

        /// <summary>
        /// Encrypts a string using OS secure store (DPAPI/Keychain) protected key.
        /// </summary>
        /// <param name="plainText">The plain text to encrypt.</param>
        /// <returns>The encrypted string, or the original value if it is null or empty.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the OS secure store is unavailable or encryption fails.</exception>
        private string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
            {
                return plainText;
            }

            var key = this.EncryptionKeySource();
            if (key == null)
            {
                throw new InvalidOperationException("Cannot encrypt setting: OS secure store is unavailable.");
            }

            // AesGcm throws PlatformNotSupportedException where the runtime lacks it
            // (net7.0 on macOS). Those platforms keep writing the previous SH03: CBC
            // envelope — still authenticated by the OS-store key, and readable via the
            // legacy decrypt path — rather than crashing or silently storing plaintext.
            if (!AesGcm.IsSupported)
            {
                return EncryptCbcWithSecureKey(plainText, key);
            }

            return EncryptWithSecureKey(plainText, key);
        }

        /// <summary>
        /// Decrypts a string using the OS secure store protected key.
        /// </summary>
        /// <param name="encryptedText">The encrypted text.</param>
        /// <returns>The decrypted string, or <c>null</c> if decryption fails or the format is unrecognized.</returns>
        private string? Decrypt(string encryptedText)
        {
            if (string.IsNullOrEmpty(encryptedText))
            {
                return encryptedText;
            }

            try
            {
                // Accept the current secure prefix (SH04:, AES-GCM) and the legacy CBC prefixes
                // (SH03:, SH02:) for backward compatibility.
                var isGcm = encryptedText.StartsWith(SecurePrefix, StringComparison.Ordinal);
                var isCbc =
                    encryptedText.StartsWith(LegacyCbcSecurePrefix, StringComparison.Ordinal) ||
                    encryptedText.StartsWith(LegacySecurePrefix, StringComparison.Ordinal);

                if (isGcm || isCbc)
                {
                    var key = this.EncryptionKeySource();
                    if (key != null)
                    {
                        var payload = encryptedText.Substring(SecurePrefix.Length);
                        return isGcm
                            ? DecryptGcmWithSecureKey(payload, key)
                            : DecryptCbcWithSecureKey(payload, key);
                    }
                    else
                    {
                        Logger.For<SmartHopperSettings>().Warning("[Decryption] Encryption key not found for decryption");
                        return null;
                    }
                }

                // Unrecognized or unsupported format.
                Logger.For<SmartHopperSettings>().Trace("[Decryption] Unrecognized or legacy setting encountered and ignored.");
                return null;
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"[Decryption] Error decrypting: {ex.Message}");
                return null;
            }
        }

        // The OS secure store round-trip (DPAPI registry read on Windows, Keychain on
        // macOS) happens on every secret GetSetting; the key is process-lifetime stable,
        // so it is fetched once and cached. Only successful retrievals are cached, and the
        // whole lookup is serialized so two threads can never generate different keys and
        // lose whichever one encrypted data first.
        private static readonly object EncryptionKeyLock = new object();
        private static byte[]? _cachedEncryptionKey;

        /// <summary>
        /// Gets or creates the encryption key from OS secure store (DPAPI/Keychain).
        /// </summary>
        /// <returns>The encryption key, or null if not available.</returns>
        private static byte[] GetOrCreateEncryptionKey()
        {
            const string keyName = "SmartHopper.EncryptionKey";

            lock (EncryptionKeyLock)
            {
                if (_cachedEncryptionKey != null)
                {
                    return _cachedEncryptionKey;
                }

                try
                {
                    // Try to retrieve existing key first
                    // 256-bit key expected
                    var existingKey = GetSecureData(keyName);
                    if (existingKey != null && existingKey.Length == 32)
                    {
                        Logger.For<SmartHopperSettings>().Trace("[SecureStore] Retrieved existing encryption key from OS secure store");
                        _cachedEncryptionKey = existingKey;
                        return existingKey;
                    }

                    // Generate new 256-bit encryption key
                    using (var rng = RandomNumberGenerator.Create())
                    {
                        var newKey = new byte[32]; // 256 bits
                        rng.GetBytes(newKey);

                        // Store the key securely
                        if (StoreSecureData(keyName, newKey))
                        {
                            Logger.For<SmartHopperSettings>().Trace("[SecureStore] Generated and stored new encryption key in OS secure store");
                            _cachedEncryptionKey = newKey;
                            return newKey;
                        }
                        else
                        {
                            Logger.For<SmartHopperSettings>().Error("[SecureStore] Failed to store encryption key in OS secure store");
                            return null;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.For<SmartHopperSettings>().Exception(ex, $"[SecureStore] Error getting/creating encryption key: {ex.Message}");
                    return null;
                }
            }
        }

        /// <summary>
        /// Encrypts data using AES-256-GCM with the OS secure store protected key.
        /// </summary>
        /// <param name="plainText">The plain text to encrypt.</param>
        /// <param name="key">The encryption key from OS secure store.</param>
        /// <returns>The encrypted string with SH04: prefix.</returns>
        private static string EncryptWithSecureKey(string plainText, byte[] key)
        {
            var nonce = new byte[GcmNonceSize];
            RandomNumberGenerator.Fill(nonce);

            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherData = new byte[plainBytes.Length];
            var tag = new byte[GcmTagSize];

            using (var aes = new AesGcm(key))
            {
                aes.Encrypt(nonce, plainBytes, cipherData, tag);
            }

            // Combine: [nonce][tag][ciphertext]
            var result = new List<byte>();
            result.AddRange(nonce);
            result.AddRange(tag);
            result.AddRange(cipherData);

            return SecurePrefix + Convert.ToBase64String(result.ToArray());
        }

        /// <summary>
        /// Encrypts data using AES-256-CBC with the OS secure store protected key.
        /// Retained for platforms where <see cref="AesGcm"/> is unsupported (net7.0 on
        /// macOS): they keep writing the SH03: envelope they can still read back.
        /// </summary>
        /// <param name="plainText">The plain text to encrypt.</param>
        /// <param name="key">The encryption key from OS secure store.</param>
        /// <returns>The encrypted string with SH03: prefix.</returns>
        private static string EncryptCbcWithSecureKey(string plainText, byte[] key)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();

                byte[] encryptedData;
                using (var encryptor = aes.CreateEncryptor())
                using (var msEncrypt = new MemoryStream())
                using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                    csEncrypt.Write(plainBytes, 0, plainBytes.Length);
                    csEncrypt.FlushFinalBlock();
                    encryptedData = msEncrypt.ToArray();
                }

                // Combine: [iv][encrypted_data] — matches the legacy decrypt layout.
                var result = new List<byte>();
                result.AddRange(aes.IV);
                result.AddRange(encryptedData);

                return LegacyCbcSecurePrefix + Convert.ToBase64String(result.ToArray());
            }
        }

        /// <summary>
        /// Decrypts an AES-256-GCM envelope with the OS secure store protected key.
        /// </summary>
        /// <param name="encryptedData">The encrypted data (without SH04: prefix).</param>
        /// <param name="key">The encryption key from OS secure store.</param>
        /// <returns>The decrypted string.</returns>
        private static string DecryptGcmWithSecureKey(string encryptedData, byte[] key)
        {
            byte[] envelope = Convert.FromBase64String(encryptedData);
            if (envelope.Length < GcmNonceSize + GcmTagSize)
            {
                throw new CryptographicException("Encrypted payload is too short to contain a GCM envelope.");
            }

            // Extract components: [nonce][tag][ciphertext]
            byte[] nonce = new byte[GcmNonceSize];
            Array.Copy(envelope, 0, nonce, 0, GcmNonceSize);

            byte[] tag = new byte[GcmTagSize];
            Array.Copy(envelope, GcmNonceSize, tag, 0, GcmTagSize);

            byte[] cipherData = new byte[envelope.Length - GcmNonceSize - GcmTagSize];
            Array.Copy(envelope, GcmNonceSize + GcmTagSize, cipherData, 0, cipherData.Length);

            var plainBytes = new byte[cipherData.Length];
            using (var aes = new AesGcm(key))
            {
                aes.Decrypt(nonce, cipherData, tag, plainBytes);
            }

            return Encoding.UTF8.GetString(plainBytes);
        }

        /// <summary>
        /// Decrypts a legacy AES-256-CBC envelope with the OS secure store protected key.
        /// </summary>
        /// <param name="encryptedData">The encrypted data (without SH02:/SH03: prefix).</param>
        /// <param name="key">The encryption key from OS secure store.</param>
        /// <returns>The decrypted string.</returns>
        private static string DecryptCbcWithSecureKey(string encryptedData, byte[] key)
        {
            byte[] envelope = Convert.FromBase64String(encryptedData);

            // Extract components: [iv][encrypted_data]
            byte[] iv = new byte[16]; // AES IV is always 16 bytes
            Array.Copy(envelope, 0, iv, 0, 16);

            byte[] cipherData = new byte[envelope.Length - 16];
            Array.Copy(envelope, 16, cipherData, 0, cipherData.Length);

            // Decrypt data with AES
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor())
                using (var msDecrypt = new MemoryStream(cipherData))
                using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                using (var srDecrypt = new StreamReader(csDecrypt))
                {
                    return srDecrypt.ReadToEnd();
                }
            }
        }

        /// <summary>
        /// Stores data securely using OS-specific protection (DPAPI on Windows, macOS Keychain on other platforms).
        /// </summary>
        /// <param name="keyName">The name/identifier for the data.</param>
        /// <param name="data">The data to store securely.</param>
        /// <returns>True if successfully stored, false otherwise.</returns>
        private static bool StoreSecureData(string keyName, byte[] data)
        {
            try
            {
#if WINDOWS
                // Use DPAPI on Windows
                var protectedData = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                var registryPath = $@"HKEY_CURRENT_USER\SOFTWARE\SmartHopper\SecureKeys";
                Microsoft.Win32.Registry.SetValue(registryPath, keyName, Convert.ToBase64String(protectedData));
                Logger.For<SmartHopperSettings>().Trace($"[SecureStore] Stored data '{keyName}' using DPAPI in Windows Registry");
                return true;
#else
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    return MacKeychainSecureStorage.Store(keyName, data);
                }

                return false;
#endif
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"[SecureStore] Error storing secure data '{keyName}': {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Retrieves data securely using OS-specific protection (DPAPI on Windows, macOS Keychain on other platforms).
        /// </summary>
        /// <param name="keyName">The name/identifier for the data.</param>
        /// <returns>The retrieved data, or null if not found or error.</returns>
        private static byte[] GetSecureData(string keyName)
        {
            try
            {
#if WINDOWS
                // Use DPAPI on Windows
                var registryPath = $@"HKEY_CURRENT_USER\SOFTWARE\SmartHopper\SecureKeys";
                var protectedDataBase64 = Microsoft.Win32.Registry.GetValue(registryPath, keyName, null) as string;

                if (string.IsNullOrEmpty(protectedDataBase64))
                {
                    return null;
                }

                var protectedData = Convert.FromBase64String(protectedDataBase64);
                var data = ProtectedData.Unprotect(protectedData, null, DataProtectionScope.CurrentUser);
                Logger.For<SmartHopperSettings>().Trace($"[SecureStore] Retrieved data '{keyName}' using DPAPI from Windows Registry");
                return data;
#else
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    return MacKeychainSecureStorage.Retrieve(keyName);
                }

                return null;
#endif
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"[SecureStore] Error retrieving secure data '{keyName}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Migrates secrets stored with the legacy AES-CBC prefixes (SH02:, SH03:) to the current
        /// SH04: AES-GCM format. The encryption key is unchanged, so this is a safe, lossless
        /// re-encryption. Skipped entirely where <see cref="AesGcm"/> is unsupported (net7.0 on
        /// macOS): producing SH04: envelopes there would make secrets unreadable locally, while
        /// SH02:/SH03: values remain decryptable and are still handled by the warning flow.
        /// </summary>
        internal void MigrateLegacySecretsToSH04()
        {
            if (!AesGcm.IsSupported || this.ProviderSettings == null)
            {
                return;
            }

            var key = GetOrCreateEncryptionKey();
            if (key == null)
            {
                Logger.For<SmartHopperSettings>().Warning("[Migration] Cannot migrate legacy secrets to SH04: secure store key unavailable.");
                return;
            }

            bool migratedAny = false;
            List<KeyValuePair<string, Dictionary<string, object>>> providerSnapshot;
            lock (this._providerSettingsLock)
            {
                providerSnapshot = this.ProviderSettings.ToList();
            }

            foreach (var providerKvp in providerSnapshot)
            {
                var providerName = providerKvp.Key;
                var settings = providerKvp.Value;
                if (settings == null)
                {
                    continue;
                }

                var descriptors = this.GetProviderDescriptors(providerName);
                List<KeyValuePair<string, object>> settingSnapshot;
                lock (this._providerSettingsLock)
                {
                    settingSnapshot = settings.ToList();
                }

                foreach (var settingKvp in settingSnapshot)
                {
                    var settingName = settingKvp.Key;
                    var encryptedValue = settingKvp.Value?.ToString();

                    if (string.IsNullOrWhiteSpace(encryptedValue) ||
                        (!encryptedValue.StartsWith(LegacySecurePrefix, StringComparison.Ordinal) &&
                         !encryptedValue.StartsWith(LegacyCbcSecurePrefix, StringComparison.Ordinal)))
                    {
                        continue;
                    }

                    var descriptor = descriptors.FirstOrDefault(d => d.Name == settingName);
                    if (!IsSecretProviderSetting(settingName, descriptor))
                    {
                        continue;
                    }

                    try
                    {
                        var plainText = DecryptCbcWithSecureKey(encryptedValue.Substring(LegacySecurePrefix.Length), key);
                        if (string.IsNullOrWhiteSpace(plainText))
                        {
                            continue;
                        }

                        lock (this._providerSettingsLock)
                        {
                            settings[settingName] = EncryptWithSecureKey(plainText, key);
                        }

                        migratedAny = true;
                        Logger.For<SmartHopperSettings>().Trace($"[Migration] Migrated {providerName}.{settingName} to SH04: AES-GCM.");
                    }
                    catch (Exception ex)
                    {
                        Logger.For<SmartHopperSettings>().Exception(ex, $"[Migration] Failed to migrate {providerName}.{settingName}: {ex.Message}");
                    }
                }
            }

            if (migratedAny)
            {
                this.Save();
                Logger.For<SmartHopperSettings>().Trace("[Migration] Legacy secrets to SH04: migration completed and saved.");
            }
        }

        /// <summary>
        /// Determines whether any provider setting still contains a legacy SH02: encrypted value.
        /// </summary>
        /// <returns><c>true</c> if at least one SH02: value exists; otherwise <c>false</c>.</returns>
        internal bool HasSH02EncryptedValues()
        {
            if (this.ProviderSettings == null)
            {
                return false;
            }

            List<Dictionary<string, object>> providerValues;
            lock (this._providerSettingsLock)
            {
                providerValues = this.ProviderSettings.Values.ToList();
            }

            foreach (var settings in providerValues)
            {
                if (settings == null)
                {
                    continue;
                }

                List<object> settingValues;
                lock (this._providerSettingsLock)
                {
                    settingValues = settings.Values.ToList();
                }

                foreach (var value in settingValues)
                {
                    if (value?.ToString()?.StartsWith(LegacySecurePrefix, StringComparison.Ordinal) == true)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Removes all provider settings whose value starts with the legacy SH02: prefix
        /// and marks the settings as using the current SH03: encryption version.
        /// This is used on macOS after warning the user that old API keys cannot be recovered.
        /// </summary>
        internal void ClearSH02EncryptedValues()
        {
            if (this.ProviderSettings == null)
            {
                return;
            }

            List<Dictionary<string, object>> providerValues;
            lock (this._providerSettingsLock)
            {
                providerValues = this.ProviderSettings.Values.ToList();
            }

            foreach (var settings in providerValues)
            {
                if (settings == null)
                {
                    continue;
                }

                List<string> settingKeys;
                lock (this._providerSettingsLock)
                {
                    settingKeys = settings.Keys.ToList();
                }

                foreach (var key in settingKeys)
                {
                    lock (this._providerSettingsLock)
                    {
                        if (settings.TryGetValue(key, out var value)
                            && value?.ToString()?.StartsWith(LegacySecurePrefix, StringComparison.Ordinal) == true)
                        {
                            settings.Remove(key);
                        }
                    }
                }
            }
        }

        private IEnumerable<SettingDescriptor> GetProviderDescriptors(string providerName)
        {
            if (_currentlyBuildingDescriptors == null)
            {
                _currentlyBuildingDescriptors = new HashSet<string>();
            }

            if (!_currentlyBuildingDescriptors.Add(providerName))
            {
                return Enumerable.Empty<SettingDescriptor>();
            }

            try
            {
                // Materialize while the guard is held so lazily-evaluated factories are
                // covered too, and callers share one snapshot per enumeration.
                return (this.DescriptorSource(providerName) ?? Enumerable.Empty<SettingDescriptor>()).ToList();
            }
            finally
            {
                _currentlyBuildingDescriptors.Remove(providerName);
            }
        }

        /// <summary>
        /// Loads the settings from disk.
        /// </summary>
        /// <returns>The loaded settings.</returns>
        public static SmartHopperSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    // EXISTING INSTALLATION - Load settings
                    Logger.For<SmartHopperSettings>().Trace($"[Load] Loading existing settings from: {SettingsPath}");
                    var json = File.ReadAllText(SettingsPath);
                    var settings = JsonConvert.DeserializeObject<SmartHopperSettings>(json);

                    if (settings != null)
                    {
                        // Don't run IntegrityCheck during Load to avoid circular dependency with ProviderManager.
                        // IntegrityCheck should be called explicitly after both SmartHopperSettings and ProviderManager
                        // are fully initialized.

                        // Don't automatically refresh providers here to avoid circular dependency.
                        // This should happen explicitly after both SmartHopperSettings and ProviderManager
                        // are fully initialized.

                        return settings;
                    }
                }
                else
                {
                    // NEW INSTALLATION - Initialize with OS secure store encryption
                    Logger.For<SmartHopperSettings>().Trace($"[Load] First run detected - initializing new settings");

                    // Create encryption key and store it securely
                    var key = GetOrCreateEncryptionKey();
                    if (key != null)
                    {
                        Logger.For<SmartHopperSettings>().Trace($"[Load] Encryption key created and stored securely");

                        var settings = new SmartHopperSettings();

                        // Save immediately to persist the configuration
                        settings.Save();
                        Logger.For<SmartHopperSettings>().Trace($"[Load] New settings file created at: {SettingsPath}");

                        return settings;
                    }
                    else
                    {
                        Logger.For<SmartHopperSettings>().Warning($"[Load] Warning: Could not create encryption key. Secrets will not be stored until the OS secure store is available.");
                        return new SmartHopperSettings();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"[Load] Error loading settings: {ex.Message}");
            }

            // Fallback: Return default settings
            Logger.For<SmartHopperSettings>().Warning($"[Load] Returning default settings due to error");
            return new SmartHopperSettings();
        }

        /// <summary>
        /// Saves the settings to disk.
        /// </summary>
        public void Save()
        {
            try
            {
                // Ensure directory exists
                var directory = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Log what we're about to save
                Logger.For<SmartHopperSettings>().Trace($"[Settings] Saving settings to {SettingsPath}");
                Logger.For<SmartHopperSettings>().Trace($"[Settings] DefaultAIProvider: {this.DefaultAIProvider}");
                Logger.For<SmartHopperSettings>().Trace($"[Settings] DebounceTime: {this.DebounceTime}");

                // Log TrustedProviders content
                if (this.TrustedProviders != null)
                {
                    Logger.For<SmartHopperSettings>().Trace($"[Settings] TrustedProviders count: {this.TrustedProviders.Count}");
                    foreach (var kvp in this.TrustedProviders)
                    {
                        Logger.For<SmartHopperSettings>().Trace($"[Settings]   - {kvp.Key} = {kvp.Value}");
                    }
                }
                else
                {
                    Logger.For<SmartHopperSettings>().Trace($"[Settings] TrustedProviders is null");
                }

                if (this.ProviderSettings != null)
                {
                    List<KeyValuePair<string, Dictionary<string, object>>> providerSnapshot;
                    lock (this._providerSettingsLock)
                    {
                        providerSnapshot = this.ProviderSettings.ToList();
                    }

                    foreach (var providerKvp in providerSnapshot)
                    {
                        Logger.For<SmartHopperSettings>().Trace($"[Settings] Provider '{providerKvp.Key}' has {providerKvp.Value?.Count ?? 0} settings");
                        List<KeyValuePair<string, object>> settingSnapshot;
                        lock (this._providerSettingsLock)
                        {
                            settingSnapshot = providerKvp.Value?.ToList() ?? new List<KeyValuePair<string, object>>();
                        }

                        foreach (var settingKvp in settingSnapshot)
                        {
                            // Don't log the actual values of secrets
                            var descriptor = this.GetProviderDescriptors(providerKvp.Key)
                                .FirstOrDefault(d => d.Name == settingKvp.Key);
                            var isSecret = IsSecretProviderSetting(settingKvp.Key, descriptor);

                            Logger.For<SmartHopperSettings>().Trace($"[Settings]   - {settingKvp.Key} = {(isSecret ? "<secret>" : settingKvp.Value)}");
                        }
                    }
                }

                string json;
                lock (SettingsFileSaveLock)
                {
                    lock (this._providerSettingsLock)
                    {
                        json = JsonConvert.SerializeObject(this, Formatting.Indented);
                    }

                    // Use a unique staging file per save: another Rhino process may save
                    // concurrently, and a shared .tmp name would let one process move the
                    // other process's snapshot before its owner can publish it.
                    var temporaryPath = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        File.WriteAllText(temporaryPath, json);
                        File.Move(temporaryPath, SettingsPath, overwrite: true);
                    }
                    finally
                    {
                        if (File.Exists(temporaryPath))
                        {
                            File.Delete(temporaryPath);
                        }
                    }
                }

                Logger.For<SmartHopperSettings>().Trace($"[Settings] Settings saved successfully ({json.Length} bytes)");

                // After saving, refresh all providers
                this.RefreshProvidersLocalStorage();

                // Notify listeners that settings have been saved/updated
                try
                {
                    this.SettingsSaved?.Invoke(this, EventArgs.Empty);
                }
                catch (Exception evEx)
                {
                    Logger.For<SmartHopperSettings>().Error($"[Settings] Error notifying SettingsSaved listeners: {evEx.Message}");
                }
            }
            catch (Exception ex)
            {
                Logger.For<SmartHopperSettings>().Exception(ex, $"Error saving settings: {ex.Message}");
            }
        }
    }
}
