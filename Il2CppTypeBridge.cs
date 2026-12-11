using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace EFTEffectManager
{
    /// <summary>
    /// Maps managed types to IL2CPP types. Have to remember InjectedMonoTypes
    /// </summary>
    internal static class Il2CppTypeBridge
    {
        // active / offline / network
        private static readonly Dictionary<Type, Il2CppSystem.Type> NativeByManaged = new Dictionary<Type, Il2CppSystem.Type>();
        private static readonly Dictionary<nint, Type> ManagedByClassPointer = new Dictionary<nint, Type>();

        // names, icons and UI
        private static readonly Dictionary<Type, Il2CppSystem.Type> IdentityByManaged = new Dictionary<Type, Il2CppSystem.Type>();
        private static readonly Dictionary<nint, Type> ManagedByIdentityPointer = new Dictionary<nint, Type>();

        // managed marker interface
        private static readonly Dictionary<Type, Il2CppSystem.Type> IdentityByMarker = new Dictionary<Type, Il2CppSystem.Type>();

        /// <summary>
        /// Remember the native type of a injected effect class
        /// </summary>
        internal static void RegisterManaged(Type managed, Il2CppSystem.Type native)
        {
            if ((object)managed == null || native == null)
            {
                return;
            }

            NativeByManaged[managed] = native;

            nint classPointer = ClassPointerOf(native);
            if (classPointer != IntPtr.Zero)
            {
                ManagedByClassPointer[classPointer] = managed;
            }
        }

        /// <summary
        /// >Remember the identity type its counterparts
        /// </summary>
        internal static void RegisterIdentity(Type managed, Il2CppSystem.Type native)
        {
            if ((object)managed == null || native == null)
            {
                return;
            }

            IdentityByManaged[managed] = native;
            nint classPointer = ClassPointerOf(native);

            if (classPointer != IntPtr.Zero && !ManagedByIdentityPointer.ContainsKey(classPointer))
            {
                ManagedByIdentityPointer[classPointer] = managed;
            }
        }

        /// <summary>
        /// Let the icon/options API keep working with System.Types
        /// </summary>
        internal static void RegisterMarker(Type marker, Il2CppSystem.Type native)
        {
            if ((object)marker != null && native != null)
            {
                IdentityByMarker[marker] = native;
            }
        }

        internal static Il2CppSystem.Type ToIl2Cpp(Type managed)
        {
            if ((object)managed == null)
            {
                return null;
            }

            if (IdentityByManaged.TryGetValue(managed, out Il2CppSystem.Type native) || IdentityByMarker.TryGetValue(managed, out native)
                                                                                     || NativeByManaged.TryGetValue(managed, out native))
            {
                return native;
            }

            // Normal game type
            try
            {
                return Il2CppType.From(managed, false);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Compare two interop wrappers by their native object
        /// </summary>
        internal static bool SameInstance(IIl2CppObjectBase left, IIl2CppObjectBase right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            try
            {
                return left.Pointer == right.Pointer;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Compare native types by their IL2CPP class
        /// </summary>
        internal static bool SameType(Il2CppSystem.Type left, Il2CppSystem.Type right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            try
            {
                return ClassPointerOf(left) == ClassPointerOf(right);
            }
            catch
            {
                return false;
            }
        }

        internal static Type ToManaged(Il2CppSystem.Type native)
        {
            if (native == null)
            {
                return null;
            }

            nint classPointer = ClassPointerOf(native);
            if (classPointer != IntPtr.Zero && ManagedByClassPointer.TryGetValue(classPointer, out Type managed))
            {
                return managed;
            }

            if (classPointer != IntPtr.Zero && ManagedByIdentityPointer.TryGetValue(classPointer, out managed))
            {
                return managed;
            }

            try
            {
                return Il2CppType.ToManaged(native);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Concrete managed type of an IL2CPP object
        /// </summary>
        internal static Type ToManagedInstance(IIl2CppObjectBase instance)
        {
            if (instance == null)
            {
                return null;
            }

            try
            {
                nint classPointer = IL2CPP.il2cpp_object_get_class(instance.Pointer);
                if (classPointer != IntPtr.Zero)
                {
                    if (ManagedByClassPointer.TryGetValue(classPointer, out Type managed) || ManagedByIdentityPointer.TryGetValue(classPointer, out managed))
                    {
                        return managed;
                    }
                }
            }
            catch
            {
                // Fall through
            }

            return instance.GetType();
        }

        /// <summary>
        /// Build the component array used by UnityEngine.GameObject construct
        /// </summary>
        internal static Il2CppReferenceArray<Il2CppSystem.Type> Components(params Type[] types)
        {
            var native = new Il2CppSystem.Type[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                native[i] = Il2CppType.From(types[i], false);
            }

            return new Il2CppReferenceArray<Il2CppSystem.Type>(native);
        }

        private static nint ClassPointerOf(Il2CppSystem.Type native)
        {
            return IL2CPP.il2cpp_class_from_system_type(native.Pointer);
        }
    }
}
