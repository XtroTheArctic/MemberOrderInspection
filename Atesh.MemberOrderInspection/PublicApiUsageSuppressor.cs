using System;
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
        public ImplicitUseFlags SuppressUsageInspectionsOnElement(IDeclaredElement Element)
        {
            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule)) return ImplicitUseFlags.Empty;

            for (var ContainingType = Member.GetContainingType(); ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC) return ImplicitUseFlags.Empty;
            }

            var Project = ProjectModule.Project;
            if (!(Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) is IManagedProjectConfiguration Configuration) || Configuration.OutputType != ProjectOutputType.LIBRARY) return ImplicitUseFlags.Empty;

            // Unity gameplay assemblies are libraries too, but their public declarations are not necessarily external APIs.
            if (Configuration.DefineConstants != null)
            {
                foreach (var Define in Configuration.DefineConstants.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (Define.StartsWith("UNITY_", StringComparison.Ordinal)) return ImplicitUseFlags.Empty;
                }
            }

            foreach (var Reference in Project.GetModuleReferences(ProjectModule.TargetFrameworkId))
            {
                if (Reference.Name == "UnityEngine" || Reference.Name == "UnityEngine.CoreModule" || Reference.Name == "UnityEngine.SharedInternalsModule" || Reference.Name == "UnityEditor" || Reference.Name == "UnityEditor.CoreModule") return ImplicitUseFlags.Empty;
            }

            // Mark the declaration itself as implicitly used, not all members of a public type.
            return new ImplicitUseFlags(ImplicitUseKindFlags.Default);
        }
    }
}