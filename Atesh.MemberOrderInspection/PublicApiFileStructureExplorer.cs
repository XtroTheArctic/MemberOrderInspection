using System;
using System.Collections.Generic;
using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.Application.Settings;
using JetBrains.DocumentModel;
using JetBrains.ReSharper.Daemon.CSharp.Stages.UsageChecking;
using JetBrains.ReSharper.Daemon.Stages;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [FileStructureExplorer]
    public class PublicApiFileStructureExplorer : IFileStructureExplorer
    {
        public IFileStructure ExploreFile(IFile File, IContextBoundSettingsStore SettingsStore, Predicate<DocumentRange> IsRangeInvalidated) => File is ICSharpFile CSharpFile ? new PublicApiFileStructure(CSharpFile) : null;
    }

    internal class PublicApiFileStructure : FileStructureBase
    {
        const string InspectionId = "MemberCanBeInternal";

        public PublicApiFileStructure(ICSharpFile File) : base(File)
        {
            var PresentationHelper = new CSharpPresentationHelper();
            foreach (var Declaration in File.Descendants<ICSharpDeclaration>())
            {
                if (!PublicApiUsageSuppressor.IsPublicLibraryDeclaration(Declaration.DeclaredElement)) continue;

                var Range = PresentationHelper.LowerAccessHighlightingRange(Declaration);
                if (Range.IsValid()) WarningDisableRange.AddValue(InspectionId, new PublicApiDisableSection(Range));
            }
        }

        class PublicApiDisableSection : IDisableCodeInspectionSection
        {
            public string WarningId => InspectionId;
            public ITreeNode StartTreeNode => null;
            public ITreeNode EndTreeNode => null;
            public DocumentRange DisabledRange { get; }
            public bool Used { get; set; } = true;
            public IEnumerable<IDisableCodeInspectionSection> RelatedSections => Array.Empty<IDisableCodeInspectionSection>();

            public PublicApiDisableSection(DocumentRange Range) => DisabledRange = Range;
        }
    }
}