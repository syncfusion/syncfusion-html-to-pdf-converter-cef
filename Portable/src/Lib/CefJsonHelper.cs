// <copyright file="CefJsonHelper.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// JSON helpers over the libcef parser: parse JSON text into a
// cef_dictionary_value_t for DevTools calls and serialize value objects back
// to JSON.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Wraps cef_parse_json / cef_write_json and the small bit of
    /// cef_value_t/cef_dictionary_value_t vtable access required by the engine.
    /// </summary>
    internal static class CefJsonHelper
    {
        /// <summary>
        /// Parses a JSON object literal into a cef_dictionary_value_t. The caller
        /// owns the returned reference.
        /// </summary>
        /// <param name="json">JSON object text.</param>
        /// <returns>Pointer to the dictionary, or IntPtr.Zero on parse failure.</returns>
        internal static IntPtr ParseJsonToDictionary(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return IntPtr.Zero;
            }

            CefStringUtf16 jsonText = CefString.Wrap(json);
            try
            {
                // JSON_PARSER_OPTIONS_ALLOW_TRAILING_COMMAS == 1; use defaults (0).
                IntPtr root = CefNativeMethods.CefParseJson(ref jsonText, 0);
                if (root == IntPtr.Zero)
                {
                    return IntPtr.Zero;
                }

                try
                {
                    // cef_value_t::get_dictionary lives at:
                    // base(size + 4 fptr = 5 ptr) then is_valid, is_owned, is_read_only,
                    // is_same, is_equal, copy, get_type, get_bool, get_int, get_double,
                    // get_string, get_binary, get_dictionary.
                    int offset = Marshal.SizeOf<CefBaseRefCounted>() + 12 * IntPtr.Size;
                    IntPtr getDictionary = Marshal.ReadIntPtr(root, offset);
                    var getDict = Marshal.GetDelegateForFunctionPointer<GetDictionaryDelegate>(getDictionary);
                    IntPtr dictionary = getDict(root);
                    if (dictionary != IntPtr.Zero)
                    {
                        // The dictionary adds its own reference when returned.
                        CefObject.NativeBase.AddRef(dictionary);
                    }

                    return dictionary;
                }
                finally
                {
                    CefObject.NativeBase.Release(root);
                }
            }
            finally
            {
                CefString.Free(ref jsonText);
            }
        }

        /// <summary>
        /// Reads a string value from a dictionary by key. Returns null when the key
        /// is missing or the value is not a string.
        /// </summary>
        /// <param name="dictionary">Dictionary pointer.</param>
        /// <param name="key">Key to read.</param>
        /// <returns>The string value or null.</returns>
        internal static string GetDictionaryString(IntPtr dictionary, string key)
        {
            if (dictionary == IntPtr.Zero)
            {
                return null;
            }

            // cef_dictionary_value_t::get_value returns a cef_value_t* that the
            // caller must release; from the value, get_string returns userfree memory.
            IntPtr getValuePointer = Marshal.ReadIntPtr(dictionary, GetDictionaryValueOffset());
            var getValue = Marshal.GetDelegateForFunctionPointer<GetValueDelegate>(getValuePointer);

            CefStringUtf16 keyString = CefString.Wrap(key);
            try
            {
                IntPtr value = getValue(dictionary, ref keyString);
                if (value == IntPtr.Zero)
                {
                    return null;
                }

                try
                {
                    IntPtr getStringPointer = Marshal.ReadIntPtr(value, GetValueStringOffset());
                    var getString = Marshal.GetDelegateForFunctionPointer<GetStringDelegate>(getStringPointer);
                    IntPtr userFree = getString(value);
                    if (userFree == IntPtr.Zero)
                    {
                        return null;
                    }

                    var wrapper = Marshal.PtrToStructure<CefString.UserFree>(userFree);
                    string result = CefString.Read(new CefStringUtf16 { Str = wrapper.Str, Length = wrapper.Length, Dtor = IntPtr.Zero });
                    // cef_string_userfree_utf16_free takes the raw native
                    // pointer by value, not a struct ref (double indirection AVs).
                    CefNativeMethods.CefStringUserFreeFree(userFree);
                    return result;
                }
                finally
                {
                    CefObject.NativeBase.Release(value);
                }
            }
            finally
            {
                CefString.Free(ref keyString);
            }
        }

        /// <summary>
        /// Slot name mapping for cef_dictionary_value_t function pointers.
        /// </summary>
        private static class DictionarySlotNames
        {
            // Order per cef_values.h (cef_dictionary_value_t): is_valid(0),
            // is_owned(1), is_read_only(2), is_same(3), is_equal(4), copy(5),
            // get_size(6), clear(7), has_key(8), get_keys(9), remove(10),
            // get_type(11), get_value(12).
            internal const int GetValueIndex = 12;
        }

        /// <summary>
        /// Slot name mapping for cef_value_t function pointers.
        /// </summary>
        private static class ValueSlotNames
        {
            // Order per cef_values.h (cef_value_t): is_valid(0), is_owned(1),
            // is_read_only(2), is_same(3), is_equal(4), copy(5), get_type(6),
            // get_bool(7), get_int(8), get_double(9), get_string(10).
            internal const int GetStringIndex = 10;
        }

        /// <summary>
        /// Computes the byte offset of the dictionary get_value function pointer
        /// (slot 11 after the base — see DictionarySlotNames).
        /// </summary>
        private static int GetDictionaryValueOffset()
        {
            return Marshal.SizeOf<CefBaseRefCounted>() + DictionarySlotNames.GetValueIndex * IntPtr.Size;
        }

        /// <summary>
        /// Computes the byte offset of the value get_string function pointer
        /// (slot 10 after the base — see ValueSlotNames).
        /// </summary>
        private static int GetValueStringOffset()
        {
            return Marshal.SizeOf<CefBaseRefCounted>() + ValueSlotNames.GetStringIndex * IntPtr.Size;
        }

        /// <summary>
        /// Delegate for cef_value_t::get_dictionary.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetDictionaryDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_dictionary_value_t::get_value.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetValueDelegate(IntPtr self, ref CefStringUtf16 key);

        /// <summary>
        /// Delegate for cef_value_t::get_string.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetStringDelegate(IntPtr self);
    }
}