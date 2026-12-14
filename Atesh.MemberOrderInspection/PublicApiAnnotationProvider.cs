using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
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
using JetBrains.ReSharper.Psi.Modules;
using JetBrains.ReSharper.Psi.Util;
using JetBrains.Util;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [SolutionComponent(Instantiation.DemandAnyThreadSafe)]
    public class PublicApiAnnotationProvider : ICustomCodeAnnotationProvider
    {
        static readonly IClrTypeName PublicApiAttributeName = new ClrTypeName(typeof(PublicAPIAttribute).FullName);

        readonly ExternalAnnotationsModuleFactory AnnotationsModuleFactory;

        int FirstInvocationLogged;

        public PublicApiAnnotationProvider(ExternalAnnotationsModuleFactory AnnotationsModuleFactory)
        {
            this.AnnotationsModuleFactory = AnnotationsModuleFactory;
            WriteDiagnostic("Provider constructed.");
        }

        public CodeAnnotationNullableValue? GetNullableAttribute(IDeclaredElement Element) => null;

        public CodeAnnotationNullableValue? GetContainerElementNullableAttribute(IDeclaredElement Element) => null;

        public ICollection<IAttributeInstance> GetSpecialAttributeInstances(IClrDeclaredElement Element, AttributeInstanceCollection AttributeInstances)
        {
            // Diagnostic only: isolate component registration and invocation from synthetic attribute processing.
            if (Interlocked.Exchange(ref FirstInvocationLogged, 1) == 0) WriteDiagnostic("GetSpecialAttributeInstances invoked.");
            return Array.Empty<IAttributeInstance>();
        }

        ICollection<IAttributeInstance> CreatePublicApiAttributeInstances(IClrDeclaredElement Element, AttributeInstanceCollection AttributeInstances)
        {
            if (!IsPublicLibraryDeclaration(Element)) return Array.Empty<IAttributeInstance>();

            foreach (var AttributeInstance in AttributeInstances.GetAllOwnAttributes())
            {
                if (AttributeInstance.GetClrName().Equals(PublicApiAttributeName)) return Array.Empty<IAttributeInstance>();
            }

            var AnnotationsModule = AnnotationsModuleFactory.GetPsiModule(Element.Module.TargetFrameworkId) ?? Element.Module;
            var Project = (IProject)Element.Module.ContainingProjectModule;

            // SpecialAttributeInstance resolves in the analyzed project's context, which may not reference the annotations assembly.
            // Resolve in the external annotations context and retain the resolved type instead.
            using (CompilationContextCookie.OverrideOrCreate(AnnotationsModule.GetResolveContextEx(Project)))
            {
                var AttributeTypeElement = TypeFactory.CreateTypeByCLRName(PublicApiAttributeName, NullableAnnotation.Unknown, AnnotationsModule).GetTypeElement();
                if (AttributeTypeElement == null) return Array.Empty<IAttributeInstance>();

                foreach (var Constructor in AttributeTypeElement.Constructors)
                {
                    if (Constructor.IsDefault) return new IAttributeInstance[] { new PublicApiAttributeInstance(TypeFactory.CreateType(AttributeTypeElement, Array.Empty<IType>()), Constructor) };
                }
            }

            return Array.Empty<IAttributeInstance>();
        }

        static void WriteDiagnostic(string Message)
        {
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "BOOK-357-PublicApiAnnotationProvider.log"), $"{DateTime.UtcNow:O} {Message}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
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

        class PublicApiAttributeInstance : IAttributeInstance
        {
            public IConstructor Constructor { get; }
            public int PositionParameterCount => 0;
            public int NamedParameterCount => 0;

            readonly IDeclaredType AttributeType;

            public PublicApiAttributeInstance(IDeclaredType AttributeType, IConstructor Constructor)
            {
                this.AttributeType = AttributeType;
                this.Constructor = Constructor;
            }

            public IClrTypeName GetClrName() => PublicApiAttributeName;
            public string GetAttributeShortName() => PublicApiAttributeName.ShortName;
            public IDeclaredType GetAttributeType() => AttributeType;
            public IEnumerable<AttributeValue> PositionParameters() => Array.Empty<AttributeValue>();
            public AttributeValue PositionParameter(int Index) => AttributeValue.BAD_VALUE;
            public IEnumerable<Pair<string, AttributeValue>> NamedParameters() => Array.Empty<Pair<string, AttributeValue>>();
            public AttributeValue NamedParameter(string Name) => AttributeValue.BAD_VALUE;
        }
    }
}