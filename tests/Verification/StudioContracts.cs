using System.Xml.Linq;
using DXSharp.Noesis.Studio;
using OrbitalCommand;
using Starfighter;

static class StudioContracts {
    static readonly Type[] Orbital = [typeof(CommandDeck), typeof(ShipViewModel), typeof(LogEntry), typeof(PlanetMarker), typeof(OrbitSegment), typeof(SolarWorldLabel)];
    static readonly Type[] Fighter = [typeof(StarfighterGame), typeof(FeedItem), typeof(RadarContact)];

    public static void Run( string repository, bool export ) {
        Verify( Path.Combine( repository, "samples", "OrbitalCommand", "Ui" ), Orbital, export );
        Verify( Path.Combine( repository, "samples", "Starfighter", "Ui" ), Fighter, export );
    }

    static void Verify( string root, Type[] types, bool export ) {
        var directory = Path.Combine( root, ".noesis", "data", "structures" );
        var contracts = types.ToDictionary( type => type, type => XElement.Load( Path.Combine( directory, type.FullName + ".xml" ) )
            .Elements( "Property" ).Select( p => (string)p.Attribute( "Name" )! ).ToArray( ) );
        if ( export ) StudioSchema.Export( root, contracts );
        foreach ( var type in types ) {
            var path = Path.Combine( directory, type.FullName + ".xml" );
            var expected = StudioSchema.Describe( type, types, contracts[type] );
            var actual = XElement.Load( path );
            static string[] Normalize( XElement xml ) => xml.Elements( "Property" )
                .Select( p => string.Join( "|", (string?)p.Attribute( "Name" ), (string?)p.Attribute( "Type" ), (string?)p.Attribute( "SubType" ) ) )
                .OrderBy( s => s, StringComparer.Ordinal ).ToArray( );
            if ( !Normalize( actual ).SequenceEqual( Normalize( expected ) ) )
                throw new InvalidDataException( $"Studio schema drift: {path}" );
        }
        foreach ( var path in Directory.EnumerateFiles( Path.Combine( root, ".noesis", "data", "sets" ), "*.xaml" ) ) {
            var document = XElement.Load( path );
            foreach ( var element in document.DescendantsAndSelf( ) ) {
                var name = element.Name.LocalName;
                if ( name.Contains( '.' ) ) {
                    var parts = name.Split( '.' );
                    var owner = types.Single( t => t.Name == parts[0] );
                    if ( !contracts[owner].Contains( parts[1] ) ) throw new InvalidDataException( $"Unknown dataset member {name}: {path}" );
                    continue;
                }
                var type = types.Single( t => t.Name == name );
                foreach ( var attribute in element.Attributes( ).Where( a => !a.IsNamespaceDeclaration ) )
                    if ( !contracts[type].Contains( attribute.Name.LocalName ) )
                        throw new InvalidDataException( $"Unknown dataset property {name}.{attribute.Name}: {path}" );
            }
        }
        Console.WriteLine( $"PASS: Studio contracts for {Path.GetFileNameWithoutExtension( Directory.GetFiles( root, "*.noesis" ).Single( ) )}" );
    }
}
