using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.Application.Parts;
using JetBrains.Application.Settings;
using JetBrains.Metadata.Reader.API;
using JetBrains.Metadata.Reader.Impl;
using JetBrains.ProjectModel;
using JetBrains.ProjectModel.Properties;
using JetBrains.ProjectModel.Properties.Managed;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CodeAnnotations;
using JetBrains.ReSharper.Psi.Impl.Reflection2.ExternalAnnotations;
using JetBrains.ReSharper.Psi.Impl.Special;
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Util;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [PsiComponent(Instantiation.DemandAnyThreadSafe)]
    public class PublicApiAnnotationProvider : ISyntheticElementCodeAnnotationProvider
    {
        static readonly IClrTypeName UsedImplicitlyAttributeName = new ClrTypeName(typeof(UsedImplicitlyAttribute).FullName);

        readonly ExternalAnnotationsModuleFactory AnnotationsModuleFactory;

        public PublicApiAnnotationProvider(ExternalAnnotationsModuleFactory AnnotationsModuleFactory)
        {
            this.AnnotationsModuleFactory = AnnotationsModuleFactory;
        }

        public IList<IAttributeInstance> GetAttributeInstances(IClrDeclaredElement Element)
        {
            if (!IsPublicLibraryDeclaration(Element)) return Array.Empty<IAttributeInstance>();
            if (Element is IAttributesOwner AttributesOwner && AttributesOwner.HasAttributeInstance(UsedImplicitlyAttributeName, AttributesSource.Self)) return Array.Empty<IAttributeInstance>();

            return new IAttributeInstance[] { new SpecialAttributeInstance(UsedImplicitlyAttributeName, AnnotationsModuleFactory.GetPsiModule(Element.Module.TargetFrameworkId) ?? Element.Module) };
        }

        static bool IsPublicLibraryDeclaration(IDeclaredElement Element)
        {
            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule)) return false;

            for (var ContainingType = Member.GetContainingType(); ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC) return false;
            }

            var Project = ProjectModule.Project;
            if (!Project.GetSolution().GetSettingsStore().GetValue((AteshSettings Settings) => Settings.TreatPublicLibraryDeclarationsAsImplicitlyUsed)) return false;

            return Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) is IManagedProjectConfiguration Configuration && Configuration.OutputType == ProjectOutputType.LIBRARY;
        }
    }
}