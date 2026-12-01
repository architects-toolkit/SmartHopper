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

namespace SmartHopper.Providers.OpenAI
{
    /// <summary>
    /// Represents an OAuth <c>access_denied</c> callback. This is terminal for the
    /// current authorization attempt: consent or ChatGPT plan usage was not granted.
    /// </summary>
    internal sealed class ChatGptOAuthAccessDeniedException : InvalidOperationException
    {
        /// <summary>Initializes a new instance of the <see cref="ChatGptOAuthAccessDeniedException"/> class.</summary>
        /// <param name="message">The sanitized authorization error.</param>
        public ChatGptOAuthAccessDeniedException(string message)
            : base(message)
        {
        }
    }
}
