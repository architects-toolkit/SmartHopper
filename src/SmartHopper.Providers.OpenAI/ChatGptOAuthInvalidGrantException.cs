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
    /// Represents a terminal OAuth <c>invalid_grant</c> response. During sign-in this
    /// means the one-time authorization code was rejected and a fresh authorization
    /// may be started with the already issued client registration.
    /// </summary>
    internal sealed class ChatGptOAuthInvalidGrantException : InvalidOperationException
    {
        /// <summary>Initializes a new instance of the <see cref="ChatGptOAuthInvalidGrantException"/> class.</summary>
        /// <param name="message">The sanitized token-endpoint error.</param>
        public ChatGptOAuthInvalidGrantException(string message)
            : base(message)
        {
        }
    }
}
