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
using System.Drawing;
using Grasshopper.Kernel;
using SmartHopper.Components.Knowledge;
using SmartHopper.Components.Properties;

namespace SmartHopper.Components.Input
{
    /// <summary>
    /// Input adapter that converts a local file via <c>file2md</c> and packages its Markdown
    /// plus visual evidence into an <c>AIInputPayload</c> emitted on the <c>Input &gt;</c> output,
    /// ready to wire into any AI output component. Also emits the plain
    /// <c>Markdown</c>/<c>Rendered Pages</c>/<c>Images</c>/<c>Format</c> outputs like
    /// <see cref="File2MdComponent"/>. Supports PDF, DOCX, XLSX, PPTX, HTML, CSV, JSON, XML, TXT,
    /// EML, EPUB, RTF, and more. Packaging is fully local — no provider call is made.
    /// </summary>
    public class File2AIComponent : FileToMarkdownComponentBase
    {
        /// <inheritdoc/>
        public override Guid ComponentGuid => new Guid("AC2DDCD0-B4E9-4B99-80DA-CA9F9BBCD4C9");

        /// <inheritdoc/>
        protected override Bitmap Icon => Resources.File2AI;

        /// <inheritdoc/>
        public override GH_Exposure Exposure => GH_Exposure.tertiary;

        /// <summary>
        /// Initializes a new instance of the <see cref="File2AIComponent"/> class.
        /// </summary>
        public File2AIComponent()
            : base(
                "File to AI",
                "File2AI",
                "Convert a local file (PDF, DOCX, XLSX, PPTX, HTML, CSV, JSON, XML, TXT, EML, EPUB, RTF, etc.) to Markdown and visual evidence packaged as one ordered multimodal payload ready to wire into any AI output component. PDF sources include rendered pages; no provider call is made while packaging.",
                "SmartHopper",
                "B. Input")
        {
        }

        /// <inheritdoc/>
        protected override bool EmitInputPayload => true;
    }
}
