using System.Collections;
using System.Reflection;
using System.Xml.Linq;
using System.Windows.Input;

namespace DXSharp.Noesis.Studio;

/// <summary>Exports explicitly selected presentation contracts without constructing view models.</summary>
public static class StudioSchema {
    public static XElement Describe( Type type, IEnumerable<Type> contracts, IEnumerable<string>? properties = null ) {
        ArgumentNullException.ThrowIfNull( type );
        if ( !type.IsClass || type.IsGenericType || type.IsNested || string.IsNullOrEmpty( type.Namespace ) )
            throw new ArgumentException( "Studio contracts must be non-generic, top-level named classes.", nameof(type) );
        var known = contracts.ToHashSet( );
        var filter = properties?.ToHashSet( StringComparer.Ordinal );
        var result = new XElement( "Class", new XAttribute( "Name", type.Name ) );
        foreach ( var property in type.GetProperties( BindingFlags.Public | BindingFlags.Instance ).OrderBy( p => p.Name, StringComparer.Ordinal ) ) {
            if ( property.GetMethod?.IsPublic != true || property.GetIndexParameters( ).Length != 0 ||
                 (filter is not null && !filter.Contains( property.Name )) ) continue;
            var mapped = Map( property.PropertyType, known );
            if ( mapped is null ) continue;
            var node = new XElement( "Property", new XAttribute( "Name", property.Name ), new XAttribute( "Type", mapped.Value.Kind ) );
            if ( mapped.Value.SubType is { } sub ) node.Add( new XAttribute( "SubType", sub ) );
            result.Add( node );
        }
        if ( filter is not null ) {
            var missing = filter.Except( result.Elements( "Property" ).Select( p => (string)p.Attribute( "Name" )! ) ).ToArray( );
            if ( missing.Length != 0 ) throw new InvalidDataException( $"Unsupported or missing properties on {type.FullName}: {string.Join( ", ", missing )}" );
        }
        return result;
    }

    static (string Kind, string? SubType)? Map( Type type, HashSet<Type> known ) {
        type = Nullable.GetUnderlyingType( type ) ?? type;
        if ( typeof(ICommand).IsAssignableFrom( type ) ) return null;
        if ( type == typeof(string) || type.IsEnum ) return ("String", null);
        if ( type == typeof(bool) ) return ("Boolean", null);
        if ( Type.GetTypeCode( type ) is TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or
            TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal )
            return ("Number", null);
        if ( known.Contains( type ) ) return ("Object", type.FullName);
        var element = type.IsArray ? type.GetElementType( ) : type.GetInterfaces( ).Append( type )
            .FirstOrDefault( t => t.IsGenericType && t.GetGenericTypeDefinition( ) == typeof(IEnumerable<>) )?.GetGenericArguments( )[0];
        if ( element is not null && known.Contains( element ) ) return ("Collection", element.FullName);
        return null;
    }

    /// <summary>Updates only the specified contract files; designer-authored sets are never modified.</summary>
    public static void Export( string projectDirectory, IReadOnlyDictionary<Type, string[]> contracts ) {
        ArgumentException.ThrowIfNullOrWhiteSpace( projectDirectory );
        if ( !Directory.EnumerateFiles( projectDirectory, "*.noesis" ).Any( ) )
            throw new InvalidDataException( $"No Studio project found in {projectDirectory}" );
        var output = Path.Combine( projectDirectory, ".noesis", "data", "structures" );
        var documents = contracts.Select( entry => (Name: entry.Key.FullName!, Xml: Describe( entry.Key, contracts.Keys, entry.Value )) ).ToArray( );
        Directory.CreateDirectory( output );
        foreach ( var document in documents ) {
            var path = Path.Combine( output, document.Name + ".xml" );
            var text = document.Xml.ToString( ) + Environment.NewLine;
            if ( File.Exists( path ) && File.ReadAllText( path ) == text ) continue;
            var temporary = path + "." + Guid.NewGuid( ).ToString( "N" ) + ".tmp";
            try { File.WriteAllText( temporary, text ); File.Move( temporary, path, true ); }
            finally { if ( File.Exists( temporary ) ) File.Delete( temporary ); }
        }
    }
}
