using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace DaoTriThuc.Domain.Combat.Core
{
    internal sealed class CombatJsonValue
    {
        private readonly XElement _element;

        private CombatJsonValue(XElement element, string path)
        {
            _element = element;
            Path = path;
        }

        internal string Path { get; }

        internal static CombatJsonValue Parse(string json)
        {
            if (json is null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), new XmlDictionaryReaderQuotas());
                var document = XDocument.Load(reader);
                return new CombatJsonValue(document.Root!, "$");
            }
            catch (XmlException exception)
            {
                throw new FormatException("Invalid combat JSON.", exception);
            }
        }

        internal CombatJsonValue Get(string name) =>
            Optional(name) ?? throw new FormatException($"Missing required combat config key {Path}.{name}.");

        internal CombatJsonValue? Optional(string name)
        {
            RequireType("object");
            XElement[] matches = _element.Elements(name).Take(2).ToArray();
            if (matches.Length > 1)
            {
                throw new FormatException($"Duplicate combat config key {Path}.{name}.");
            }

            return matches.Length == 0 ? null : new CombatJsonValue(matches[0], Path + "." + name);
        }

        internal IEnumerable<CombatJsonValue> Properties()
        {
            RequireType("object");
            return _element.Elements().Select(element => Get(element.Name.LocalName));
        }

        internal IReadOnlyList<T> Array<T>(Func<CombatJsonValue, T> read)
        {
            RequireType("array");
            return System.Array.AsReadOnly(_element.Elements()
                .Select((element, index) => read(new CombatJsonValue(element, $"{Path}[{index}]"))).ToArray());
        }

        internal string String()
        {
            RequireType("string");
            return !string.IsNullOrWhiteSpace(_element.Value) ? _element.Value : throw Error("must be non-empty");
        }

        internal int Int(int min = 0, int max = int.MaxValue)
        {
            RequireType("number");
            if (!int.TryParse(_element.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value)
                || value < min || value > max)
            {
                throw Error($"must be an integer between {min} and {max}");
            }

            return value;
        }

        internal bool Bool()
        {
            RequireType("boolean");
            return XmlConvert.ToBoolean(_element.Value);
        }

        internal string Name => _element.Name.LocalName;

        internal FormatException Error(string message) => new FormatException($"Combat config {Path} {message}.");

        private void RequireType(string type)
        {
            if ((string?)_element.Attribute("type") != type)
            {
                throw Error("must be of type " + type);
            }
        }
    }
}
