using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace BuyuClient.Net
{
    // The WebGL wire contract consists of public DTO fields and flat anonymous
    // requests. Keep the BCL JSON parser and writer, without the general-purpose
    // serializer's converter factories, emitted accessors and regex dependency.
    internal static class BuyuWebJson
    {
        private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> Fields = new();

        public static byte[] Encode(object body)
        {
            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream);
            writer.WriteStartObject();
            foreach (var property in body.GetType().GetProperties(PublicInstance))
            {
                string name = property.Name;
                switch (property.GetValue(body))
                {
                    case null: writer.WriteNull(name); break;
                    case string text: writer.WriteString(name, text); break;
                    case bool flag: writer.WriteBoolean(name, flag); break;
                    case int i: writer.WriteNumber(name, i); break;
                    case uint u: writer.WriteNumber(name, u); break;
                    case long l: writer.WriteNumber(name, l); break;
                    case ulong id: writer.WriteNumber(name, id); break;
                    case float f: writer.WriteNumber(name, f); break;
                    case double d: writer.WriteNumber(name, d); break;
                    default: throw new NotSupportedException("Unsupported request field " + name);
                }
            }
            writer.WriteEndObject();
            writer.Flush();
            return stream.ToArray();
        }

        public static T Decode<T>(byte[] bytes)
        {
            using var doc = JsonDocument.Parse(bytes);
            return Decode<T>(doc.RootElement);
        }

        public static T Decode<T>(JsonElement element) => (T)Read(typeof(T), element);

        private static object Read(Type type, JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                if (type.IsValueType) throw new JsonException("Unexpected null " + type.Name);
                return null;
            }
            bool quoted = value.ValueKind == JsonValueKind.String;
            var culture = CultureInfo.InvariantCulture;
            if (type == typeof(string)) return value.GetString();
            if (type == typeof(bool)) return value.GetBoolean();
            if (type == typeof(uint)) return quoted ? uint.Parse(value.GetString(), culture) : value.GetUInt32();
            if (type == typeof(int)) return quoted ? int.Parse(value.GetString(), culture) : value.GetInt32();
            if (type == typeof(long)) return quoted ? long.Parse(value.GetString(), culture) : value.GetInt64();
            if (type == typeof(ulong)) return quoted ? ulong.Parse(value.GetString(), culture) : value.GetUInt64();
            if (type == typeof(float)) return quoted ? float.Parse(value.GetString(), NumberStyles.Float, culture) : value.GetSingle();

            // Types come exclusively from the static response fields, never from the payload.
            var result = Activator.CreateInstance(type);
            if (result is IList list)
            {
                var item = type.GetGenericArguments()[0];
                foreach (var entry in value.EnumerateArray()) list.Add(Read(item, entry));
                return list;
            }
            if (result is IDictionary map)
            {
                var args = type.GetGenericArguments();
                foreach (var entry in value.EnumerateObject())
                {
                    object key = args[0] == typeof(uint) ? uint.Parse(entry.Name, culture) : entry.Name;
                    map[key] = Read(args[1], entry.Value);
                }
                return map;
            }
            if (type.Namespace != typeof(BuyuWebJson).Namespace || type.IsValueType)
                throw new NotSupportedException("Unsupported response type " + type.Name);
            // Unity's HTTP callbacks run on the main thread.
            if (!Fields.TryGetValue(type, out var fields))
            {
                fields = new Dictionary<string, FieldInfo>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in type.GetFields(PublicInstance)) fields.Add(field.Name, field);
                Fields.Add(type, fields);
            }
            foreach (var entry in value.EnumerateObject())
                if (fields.TryGetValue(entry.Name, out var field))
                    field.SetValue(result, Read(field.FieldType, entry.Value));
            return result;
        }
    }

    // Event keys are optional. Keep the live JsonElement views inside the event's using scope.
    internal readonly struct TableEventJson : IDisposable
    {
        private readonly JsonDocument document;
        public TableEventJson(string text) => document = JsonDocument.Parse(string.IsNullOrEmpty(text) ? "{}" : text);
        public JsonElement? this[string key] =>
            document.RootElement.TryGetProperty(key, out var field) && field.ValueKind != JsonValueKind.Null
                ? field : null;
        public void Dispose() => document.Dispose();
    }
}
