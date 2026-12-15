using System.Collections.Generic;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.Util;

namespace Atesh.MemberOrderInspection
{
    partial class RecursiveElementProcessor : IRecursiveElementProcessor
    {
        public bool ProcessingIsFinished => false;

        readonly IHighlightingConsumer Consumer;
        readonly Key<Data> DataKey = new Key<Data>("Atesh.MemberOrderInspection.Data");

        public RecursiveElementProcessor(IHighlightingConsumer Consumer) => this.Consumer = Consumer;

        public bool InteriorShouldBeProcessed(ITreeNode Element) => Element is INamespaceDeclarationHolder || Element is INamespaceBody || Element is IClassBody || Element is IInterfaceDeclaration || Element is IStructDeclaration || Element is IClassDeclaration;

        public void ProcessBeforeInterior(ITreeNode Element)
        {
            if (!IsContainer(Element)) return;

            var Data = Element.UserData.GetOrCreateDataNoLock(DataKey, () => new Data());

            var ChildStack = new Stack<ITreeNode>();
            var Child = Element.FirstChild;

            do
            {
                while (Child != null)
                {
                    if (Child is IMultipleEventDeclaration || Child is IMultipleFieldDeclaration || Child is IMultipleConstantDeclaration)
                    {
                        ChildStack.Push(Child);
                        Child = Child.FirstChild;
                    }

                    if (Child is ICSharpDeclaration Declaration)
                    {
                        var (DeclarationMemberOrder, DeclarationIsStatic) = GetMemberType(Declaration);

                        void CompareMemberOrder()
                        {
                            if (Data.CurrentMaximumMemberOrder < DeclarationMemberOrder) Data.CurrentMaximumMemberOrder = DeclarationMemberOrder;
                            else if (Data.CurrentMaximumMemberOrder > DeclarationMemberOrder) AddHighlighting(Declaration);
                        }

                        if (DeclarationMemberOrder != MemberOrder.None)
                        {
                            if (Data.CurrentMaximumMemberOrderIsStatic)
                            {
                                if (DeclarationIsStatic) CompareMemberOrder();
                                else AddHighlighting(Declaration);
                            }
                            else
                            {
                                if (DeclarationIsStatic)
                                {
                                    Data.CurrentMaximumMemberOrderIsStatic = true;
                                    Data.CurrentMaximumMemberOrder = DeclarationMemberOrder;
                                }
                                else CompareMemberOrder();
                            }
                        }
                    }

                    Child = Child.NextSibling;
                }

                Child = ChildStack.TryPop()?.NextSibling;
            } while (Child != null);
        }

        public void ProcessAfterInterior(ITreeNode Element)
        {
            if (IsContainer(Element)) Element.UserData.RemoveKey(DataKey);
        }

        void AddHighlighting(ICSharpDeclaration Declaration) => Consumer.AddHighlighting(new Highlighting(Declaration));

        class Data
        {
            public MemberOrder CurrentMaximumMemberOrder;
            public bool CurrentMaximumMemberOrderIsStatic;
        }
    }
}