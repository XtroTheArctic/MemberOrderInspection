# BOOK-357 — Public API usage suppression

## Scope

The active implementation uses ReSharper 2026.3's `ISyntheticElementCodeAnnotationProvider.GetAttributeInstances(IClrDeclaredElement)` to supply a synthetic `JetBrains.Annotations.PublicAPIAttribute` for externally accessible public declarations in managed library projects. ReSharper's `AttributeInstancesProvider` merges these instances into the element's own code annotations. `ImplicitUseAnnotationProvider.UsageAttributeUnion` recognizes PublicAPI by CLR name and configured annotation namespace, and calculates its native flags without resolving the attribute constructor. The synthetic instance uses the external annotations module for the declaration's target framework, falling back to its project module. These API signatures and consumption paths were verified in the supplied ReSharper 2026.3 DLLs; local compilation and actual inspection results remain unverified.

The previous implicit-use suppressor and file structure explorer remain in the repository but are excluded from compilation. No inspection-specific suppression, source edits, inspection severity changes, or Unity-specific exclusions are active.

The standard PublicAPI attribute uses MeansImplicitUse(WithMembers). Test its native behavior on non-public members as well as public members rather than assuming it is identical to the previous implementation.

## Manual verification

1. Build and pack the existing plugin using the instructions in ReadMe.txt, then install it in ReSharper 2026.3. If the package is already installed, increase its package version manually or uninstall it and clear its cached package under `%LOCALAPPDATA%\\JetBrains\\plugins` before reinstalling. Verify the installed DLL timestamp.
2. Create a separate C# class library targeting .NET 8 or newer (so C# 11 file-local types are available). Copy the following code to a single file. Do not add JetBrains.Annotations or suppressions. Keep another source file in the project.
3. With the plugin disabled, enable solution-wide analysis and set the non-private usage inspections and Type can be made file-local to Warning. Record the highlights. Enable the plugin, restart ReSharper if necessary, and repeat the analysis. Also repeat with solution-wide analysis disabled and simplified global usage checking enabled.
4. Check that warnings about publicly exposed types and members disappear. Also check whether native PublicAPI semantics affect internal, protected or private members of a public type. Check that unrelated inspections and the member-order inspection continue to work. A public member of an internal type is not an external API.
5. Repeat in an executable project (add an entry point): the new suppressor should not alter its inspections. Unity-generated projects with library output should behave like other library projects.

```csharp
namespace PublicApiTest
{
    public class PublicApi
    {
        public int PublicProperty { get; set; }
        internal int InternalProperty { get; set; }
        private int PrivateProperty { get; set; }

        public event System.Action PublicEvent;
        internal event System.Action InternalEvent;

        public int PublicField;
        internal int InternalField;
        private int PrivateField;

        public PublicApi() { }

        public int PublicMethod(int Value) => 42;
        internal int InternalMethod(int Value) => 42;
        protected int ProtectedMethod(int Value) => 42;
        private int PrivateMethod(int Value) => 42;

        public virtual void PublicVirtualMethod() { }
        internal virtual void InternalVirtualMethod() { }

        public class PublicNestedType { }
        internal class InternalNestedType { }
    }

    public class PublicUnusedType { }

    public class PublicFileLocalCandidate
    {
        public int GetValue() => 42;
    }

    internal class InternalFileLocalCandidate
    {
        public int GetValue() => 42;
    }

    internal class InternalType
    {
        public void PublicButNotExported() { }
        internal void InternalMethod() { }

        public class PublicNestedButNotExported { }
    }

    internal class Consumer
    {
        internal int GetValue() => new PublicFileLocalCandidate().GetValue() + new InternalFileLocalCandidate().GetValue();
    }
}
```

## Acceptance checks

Enable `MemberCanBeInternal` explicitly. In a library, use a public class and a public method from a second class in the same assembly, with no external usage, so the inspection can suggest lowering accessibility rather than reporting only unused declarations. Verify that the warnings disappear only for public API declarations, not for public declarations inside internal types or for declarations in executable projects. Verify in both editor and solution-wide analysis.

Compare the complete set of enabled non-private Warning inspections before and after installing the plugin, including unused types and members, unused parameters/return values, unassigned or non-accessed fields, events never subscribed to, reduced accessibility, static/virtual/sealed suggestions, and Type can be made file-local (`MemberCanBeFileLocal`). Some inspections may require additional examples or actual in-solution usages to trigger.

If an inspection still reports a public declaration, record its inspection ID and compare the behavior with a real `[PublicAPI]` annotation in a temporary copy of the test project. The test determines whether each inspection consults synthetic code annotations in the same way as source annotations. The proof of concept is not considered verified until tested in ReSharper.
