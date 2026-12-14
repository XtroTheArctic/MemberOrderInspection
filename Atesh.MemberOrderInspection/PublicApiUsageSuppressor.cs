using System.Threading;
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
using JetBrains.Util;
using JetBrains.Util.Logging;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [ShellComponent(Instantiation.DemandAnyThreadSafe)]
    public class PublicApiUsageSuppressor : IUsageInspectionsSuppressor
    {
        static readonly ILogger Log = Logger.GetLogger<PublicApiUsageSuppressor>();

        int FirstInvocationLogged;

        public PublicApiUsageSuppressor() => Log.Info("BOOK-357: PublicApiUsageSuppressor created.");

        public ImplicitUseFlags SuppressUsageInspectionsOnElement(IDeclaredElement Element)
        {
            if (Interlocked.Exchange(ref FirstInvocationLogged, 1) == 0) Log.Info("BOOK-357: SuppressUsageInspectionsOnElement invoked.");

            var IsProbe = Element.ShortName == "PublicApiUsageProbe" || Element.ShortName == "PublicApiUsageProbeMember";
            if (IsProbe) Log.Info($"BOOK-357: {Element.ShortName}: entered suppressor ({Element.GetType().FullName}).");

            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule))
            {
                if (IsProbe) Log.Info($"BOOK-357: {Element.ShortName}: rejected by type member, accessibility or project module filter.");
                return ImplicitUseFlags.Empty;
            }

            for (var ContainingType = Member.GetContainingType(); ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC)
                {
                    if (IsProbe) Log.Info($"BOOK-357: {Element.ShortName}: rejected by containing type accessibility filter.");
                    return ImplicitUseFlags.Empty;
                }
            }

            var Project = ProjectModule.Project;
            var Configuration = Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) as IManagedProjectConfiguration;
            if (Configuration == null || Configuration.OutputType != ProjectOutputType.LIBRARY)
            {
                if (IsProbe) Log.Info($"BOOK-357: {Element.ShortName}: rejected by project configuration filter. Project: {Project.Name}, output type: {Configuration?.OutputType}.");
                return ImplicitUseFlags.Empty;
            }

            if (IsProbe) Log.Info($"BOOK-357: {Element.ShortName}: returning implicit use flags ({ImplicitUseKindFlags.Default}).");

            // Mark the declaration itself as implicitly used, not all members of a public type.
            return new ImplicitUseFlags(ImplicitUseKindFlags.Default);
        }
    }
}