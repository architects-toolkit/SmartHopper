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

namespace SmartHopper.Core.Tests.Batch
{
    using System.Collections.Generic;
    using System.Linq;
    using SmartHopper.Core.ComponentBase.Batch;
    using Xunit;

    /// <summary>
    /// Unit tests for the Grasshopper-free batch recovery topology planner.
    /// </summary>
    public class BatchRecoveryPlannerTests
    {
#if NET7_WINDOWS
        [Fact(DisplayName = "Recovery without durable topology emits one plain-list branch [Windows]")]
#else
        [Fact(DisplayName = "Recovery without durable topology emits one plain-list branch [Core]")]
#endif
        public void Plan_NoDurableTopology_AllResultsInPlainListBranch()
        {
            var plan = BatchRecoveryPlanner.Plan(
                manifest: null,
                resultIds: new[] { "a", "b" },
                componentOutputNames: new[] { "JSON", "Used Fallback" },
                fallbackPrimaryOutputName: "JSON");

            Assert.False(plan.HadTopology);
            Assert.Empty(plan.OriginalTopologyIds);
            Assert.Equal(new[] { "a", "b" }, plan.UnmatchedIds.ToArray());
            var output = Assert.Single(plan.Outputs);
            Assert.Equal("JSON", output.ParamName);
            var branch = Assert.Single(output.Branches);
            Assert.Equal(new[] { 0 }, branch.Path);
            Assert.Equal(new[] { BatchSentinel.Wrap("a"), BatchSentinel.Wrap("b") }, branch.Items.ToArray());
        }

#if NET7_WINDOWS
        [Fact(DisplayName = "Recovery preserves durable branches and appends only unmatched ids [Windows]")]
#else
        [Fact(DisplayName = "Recovery preserves durable branches and appends only unmatched ids [Core]")]
#endif
        public void Plan_PartialTopology_AppendsUnmatchedToFinalBranch()
        {
            var manifest = CreateTwoBranchManifest();

            var plan = BatchRecoveryPlanner.Plan(
                manifest,
                resultIds: new[] { "a", "c", "b" },
                componentOutputNames: new[] { "JSON", "Used Fallback" },
                fallbackPrimaryOutputName: "JSON");

            Assert.True(plan.HadTopology);
            Assert.Equal(new[] { "a", "b" }, plan.OriginalTopologyIds.ToArray());
            Assert.Equal(new[] { "c" }, plan.UnmatchedIds.ToArray());
            var output = Assert.Single(plan.Outputs);
            Assert.Equal(3, output.Branches.Count);
            Assert.Equal(new[] { 0 }, output.Branches[0].Path);
            Assert.Equal(new[] { 1 }, output.Branches[1].Path);
            Assert.Equal(new[] { 2 }, output.Branches[2].Path);
            Assert.Equal(new[] { BatchSentinel.Wrap("c") }, output.Branches[2].Items.ToArray());

            // The durable manifest is cloned, not mutated by recovery planning.
            Assert.Equal(2, manifest.Outputs[0].Branches.Count);
        }

#if NET7_WINDOWS
        [Fact(DisplayName = "Recovery rejects topology incompatible with the target component [Windows]")]
#else
        [Fact(DisplayName = "Recovery rejects topology incompatible with the target component [Core]")]
#endif
        public void Plan_IncompatibleTopology_DegradesToPlainList()
        {
            var manifest = CreateTwoBranchManifest();

            var plan = BatchRecoveryPlanner.Plan(
                manifest,
                resultIds: new[] { "a", "b" },
                componentOutputNames: new[] { "Other Output" },
                fallbackPrimaryOutputName: "Other Output");

            Assert.False(plan.HadTopology);
            Assert.Empty(plan.OriginalTopologyIds);
            Assert.Equal(new[] { "a", "b" }, plan.UnmatchedIds.ToArray());
            var output = Assert.Single(plan.Outputs);
            Assert.Equal("Other Output", output.ParamName);
            Assert.Equal(new[] { 0 }, Assert.Single(output.Branches).Path);
        }

#if NET7_WINDOWS
        [Fact(DisplayName = "Repeated topology-less recovery does not become original topology [Windows]")]
#else
        [Fact(DisplayName = "Repeated topology-less recovery does not become original topology [Core]")]
#endif
        public void Plan_RepeatedTopologyLessRecovery_StaysPlainList()
        {
            var first = BatchRecoveryPlanner.Plan(
                manifest: null,
                resultIds: new[] { "a", "b" },
                componentOutputNames: new[] { "JSON" },
                fallbackPrimaryOutputName: "JSON");

            var second = BatchRecoveryPlanner.Plan(
                manifest: null,
                resultIds: new[] { "a", "b" },
                componentOutputNames: new[] { "JSON" },
                fallbackPrimaryOutputName: "JSON");

            Assert.False(first.HadTopology);
            Assert.False(second.HadTopology);
            Assert.Empty(second.OriginalTopologyIds);
            Assert.Equal(new[] { "a", "b" }, second.UnmatchedIds.ToArray());
        }

        private static BatchRunManifest CreateTwoBranchManifest()
        {
            return new BatchRunManifest
            {
                Outputs = new List<BatchRunManifestOutput>
                {
                    new BatchRunManifestOutput
                    {
                        ParamName = "JSON",
                        Branches = new List<BatchRunManifestBranch>
                        {
                            new BatchRunManifestBranch { Path = new[] { 0 }, Items = new List<string> { BatchSentinel.Wrap("a") } },
                            new BatchRunManifestBranch { Path = new[] { 1 }, Items = new List<string> { BatchSentinel.Wrap("b") } },
                        },
                    },
                },
            };
        }
    }
}
