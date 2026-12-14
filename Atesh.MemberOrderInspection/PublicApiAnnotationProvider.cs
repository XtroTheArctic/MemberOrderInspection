using System;
using System.Collections.Generic;
using JetBrains.Application.BuildScript.Application.Zones;
using JetBrains.Application.Parts;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CodeAnnotations;
using JetBrains.ReSharper.Psi.Impl.Reflection2.ExternalAnnotations;
using JetBrains.ReSharper.Psi.Impl.Special;

namespace Atesh.MemberOrderInspection
{
    [ZoneMarker(typeof(DaemonZone))]
    [PsiComponent(Instantiation.DemandAnyThreadSafe)]
    public partial class PublicApiAnnotationProvider : ISyntheticElementCodeAnnotationProvider
    {
        readonly ExternalAnnotationsModuleFactory AnnotationsModuleFactory;

        public PublicApiAnnotationProvider(ExternalAnnotationsModuleFactory AnnotationsModuleFactory) => this.AnnotationsModuleFactory = AnnotationsModuleFactory;

        public IList<IAttributeInstance> GetAttributeInstances(IClrDeclaredElement Element)
        {
            if (!IsPublicLibraryDeclaration(Element) || Element is IAttributesOwner AttributesOwner && AttributesOwner.HasAttributeInstance(UsedImplicitlyAttributeName, AttributesSource.Self)) return Array.Empty<IAttributeInstance>();

            return new IAttributeInstance[] { new SpecialAttributeInstance(UsedImplicitlyAttributeName, AnnotationsModuleFactory.GetPsiModule(Element.Module.TargetFrameworkId) ?? Element.Module) };
        }
    }
}