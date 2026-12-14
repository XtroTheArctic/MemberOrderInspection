using JetBrains.Annotations;
using JetBrains.Application;
using JetBrains.Application.Parts;
using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.ProjectModel;
using JetBrains.ProjectModel.Properties;
using JetBrains.ProjectModel.Properties.Managed;
using JetBrains.ReSharper.Daemon.UsageChecking;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CodeAnnotations;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Util;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [ShellComponent(Instantiation.DemandAnyThreadSafe)]
    public class PublicApiUsageSuppressor : IUsageInspectionsSuppressor
    {
        public ImplicitUseFlags SuppressUsageInspectionsOnElement(IDeclaredElement Element) => IsPublicLibraryDeclaration(Element) ? new ImplicitUseFlags(ImplicitUseKindFlags.Default) : ImplicitUseFlags.Empty;

        internal static bool IsPublicLibraryDeclaration(IDeclaredElement Element)
        {
            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule)) return false;

            for (var ContainingType = Member.GetContainingType(); ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC) return false;
            }

            var Project = ProjectModule.Project;
            if (!(Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) is IManagedProjectConfiguration Configuration) || Configuration.OutputType != ProjectOutputType.LIBRARY) return false;

            return true;
        }
    }
}