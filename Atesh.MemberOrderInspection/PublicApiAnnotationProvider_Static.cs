using JetBrains.Annotations;
using JetBrains.Metadata.Reader.API;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ProjectModel.Properties.Managed;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.Modules;

namespace Atesh.MemberOrderInspection
{
    public partial class PublicApiAnnotationProvider
    {
        static readonly IClrTypeName UsedImplicitlyAttributeName = new ClrTypeName(typeof(UsedImplicitlyAttribute).FullName);

        static bool IsPublicLibraryDeclaration(IDeclaredElement Element)
        {
            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule)) return false;

            for (var ContainingType = Member.ContainingType; ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC) return false;
            }

            var Project = ProjectModule.Project;

            if (!Project.GetSolution().GetSettingsStore().GetValue((AteshSettings Settings) => Settings.TreatPublicLibraryDeclarationsAsImplicitlyUsed)) return false;

            return Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) is IManagedProjectConfiguration Configuration && Configuration.OutputType == ProjectOutputType.LIBRARY;
        }
    }
}