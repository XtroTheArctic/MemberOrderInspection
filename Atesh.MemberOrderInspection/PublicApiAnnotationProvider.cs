using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.Application.Parts;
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
using JetBrains.Util.Dotnet.TargetFrameworkIds;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [SolutionComponent(Instantiation.DemandAnyThreadSafe)]
    public class PublicApiAnnotationProvider : ICustomCodeAnnotationProvider
    {
        static readonly IClrTypeName PublicApiAttributeName = new ClrTypeName(typeof(PublicAPIAttribute).FullName);

        readonly ExternalAnnotationsModuleFactory AnnotationsModuleFactory;

        public PublicApiAnnotationProvider(ExternalAnnotationsModuleFactory AnnotationsModuleFactory)
        {
            this.AnnotationsModuleFactory = AnnotationsModuleFactory;
        }

        public CodeAnnotationNullableValue? GetNullableAttribute(IDeclaredElement Element) => null;

        public CodeAnnotationNullableValue? GetContainerElementNullableAttribute(IDeclaredElement Element) => null;

        public ICollection<IAttributeInstance> GetSpecialAttributeInstances(IClrDeclaredElement Element, AttributeInstanceCollection AttributeInstances)
        {
            if (!IsPublicLibraryDeclaration(Element)) return Array.Empty<IAttributeInstance>();

            var AnnotationsModule = AnnotationsModuleFactory.GetPsiModule(TargetFrameworkId.Default);
            if (AnnotationsModule == null) return Array.Empty<IAttributeInstance>();

            return new IAttributeInstance[] { new SpecialAttributeInstance(PublicApiAttributeName, AnnotationsModule) };
        }

        static bool IsPublicLibraryDeclaration(IDeclaredElement Element)
        {
            if (!(Element is ITypeMember Member) || Member.GetAccessRights() != AccessRights.PUBLIC || !(Member.Module is IProjectPsiModule ProjectModule)) return false;

            for (var ContainingType = Member.GetContainingType(); ContainingType != null; ContainingType = ContainingType.GetContainingType())
            {
                if (!(ContainingType is IAccessRightsOwner AccessRightsOwner) || AccessRightsOwner.GetAccessRights() != AccessRights.PUBLIC) return false;
            }

            var Project = ProjectModule.Project;
            return Project.ProjectProperties.ActiveConfigurations.TryGetConfiguration(ProjectModule.TargetFrameworkId) is IManagedProjectConfiguration Configuration && Configuration.OutputType == ProjectOutputType.LIBRARY;
        }
    }
}