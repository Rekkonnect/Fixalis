// SPDX-FileCopyrightText: 2025-2026 Rekkonnect
// SPDX-License-Identifier: MIT

using Fixalis.Core.Utilities.General;
using Microsoft.CodeAnalysis;
using System.Reflection;

namespace Fixalis.Core.Utilities.Unsafe;

public static class UnsafeRoslyn
{
    public static class Names
    {
        public const string GreenProperty = "Green";
        public const string GreenPropertyMethodName = $"get_{GreenProperty}";
        public const string GreenNode = "Microsoft.CodeAnalysis.GreenNode";
        public const string SlotCount = "SlotCount";
        public const string GetSlot = "GetSlot";
    }

    public readonly record struct GreenNodeWrapper(object? Green)
    {
        private static readonly Func<SyntaxNode, object> _syntaxNodeGreenProperty;
        private static readonly Type _greenNodeType;
        private static readonly Func<object, int> _slotCountGetter;
        private static readonly Func<object, int, object?> _getSlotMethod;

        static GreenNodeWrapper()
        {
            var syntaxNodeType = typeof(SyntaxNode);
            var property = syntaxNodeType.GetProperty(
                Names.GreenProperty,
                BindingFlags.NonPublic | BindingFlags.Instance);
            FixalisAssert.NotNull(property);
            var greenGetter = property.GetGetMethod(true);
            FixalisAssert.NotNull(greenGetter);
            _syntaxNodeGreenProperty = greenGetter.CreateDelegate<Func<SyntaxNode, object>>();
            _greenNodeType = property.PropertyType;

            var slotCountProperty = _greenNodeType.GetProperty(
                Names.SlotCount,
                BindingFlags.Public | BindingFlags.Instance);
            var slotCountGetter = slotCountProperty?.GetGetMethod(true);
            FixalisAssert.NotNull(slotCountGetter);
            var actualSlotCountGetterDelegateType = typeof(Func<,>)
                .MakeGenericType(_greenNodeType, typeof(int));
            _slotCountGetter = slotCountGetter.CreateDelegate(actualSlotCountGetterDelegateType)
                .UnsafeAs<Func<object, int>>();

            var getSlotMethod = _greenNodeType.GetMethod(
                Names.GetSlot,
                BindingFlags.NonPublic | BindingFlags.Instance);
            FixalisAssert.NotNull(getSlotMethod);
            var actualSlotGetterDelegateType = typeof(Func<,,>)
                .MakeGenericType(_greenNodeType, typeof(int), _greenNodeType);
            _getSlotMethod = getSlotMethod.CreateDelegate(actualSlotGetterDelegateType)
                .UnsafeAs<Func<object, int, object?>>();
        }

        public bool IsEmpty => Green is null;

        public static object GreenForNode(SyntaxNode node)
        {
            return _syntaxNodeGreenProperty(node);
        }

        public static GreenNodeWrapper GreenWrapperForNode(SyntaxNode node)
        {
            return new(GreenForNode(node));
        }

        public int SlotCount()
        {
            if (Green is null)
            {
                return 0;
            }
            return _slotCountGetter(Green);
        }

        public object? SlotAtIndex(int index)
        {
            if (Green is null)
            {
                return null;
            }
            return _getSlotMethod(Green, index);
        }

        public GreenNodeWrapper WrappedSlotAtIndex(int index)
        {
            var slot = SlotAtIndex(index);
            return new(slot);
        }

        public IEnumerable<GreenNodeWrapper> DescendantsAndSelf()
        {
            yield return this;
            var count = SlotCount();
            for (int i = 0; i < count; i++)
            {
                var slot = WrappedSlotAtIndex(i);
                foreach (var node in slot.DescendantsAndSelf())
                {
                    yield return node;
                }
            }
        }
    }
}

