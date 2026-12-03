/// <summary>
/// Entry point for the Content Builder project, 
/// which when executed will build content according to the "Content Collection Strategy" defined in the Builder class.
/// </summary>
/// <remarks>
/// Make sure to validate the directory paths in the "ContentBuilderParams" for your specific project.
/// For more details regarding the Content Builder, see the MonoGame documentation: <tbc.>
/// </remarks>

using Microsoft.Xna.Framework.Content.Pipeline;
using MonoGame.Extended.Content.Pipeline.Json;
using MonoGame.Extended.Content.Pipeline.TextureAtlases;
using MonoGame.Extended.Content.Pipeline.Tilemaps;
using MonoGame.Extended.Content.Pipeline.Tilemaps.Tiled;
using MonoGame.Framework.Content.Pipeline.Builder;
using WreckitLeague.ContentReaders.Vehicles;

var contentCollectionArgs = new ContentBuilderParams()
{
    Mode = ContentBuilderMode.Builder,
    WorkingDirectory = $"{AppContext.BaseDirectory}../../", // path to where your content folder can be located
    SourceDirectory = "Assets", // Not actually needed as this is the default, but added for reference
    Platform = TargetPlatform.DesktopGL
};
var builder = new Builder();

if (args is not null && args.Length > 0)
{
    builder.Run(args);
}
else
{
    builder.Run(contentCollectionArgs);
}

return builder.FailedToBuild > 0 ? -1 : 0;

public class Builder : ContentBuilder
{
    public override IContentCollection GetContentCollection()
    {
        var contentCollection = new ContentCollection();

        // Include the tilesets
        var tilesetImporter = new TilemapTilesetImporter();
        var tilesetProcessor = new TilemapTilesetProcessor();

        contentCollection.Include("Maps/Test/test-tileset.tsx", tilesetImporter, tilesetProcessor);

        // Include the tilemaps
        var tiledMapImporter = new TiledTilemapImporter();
        var tiledMapProcessor = new TilemapProcessor();

        contentCollection.Include("Maps/Test/test-tilemap.tmx", tiledMapImporter, tiledMapProcessor);

        // Include the vehicle textures
        contentCollection.Include("Vehicles/vehicle-textures.png");

        // Include all vehicle assets in the content build.
        var texturePackerJsonImporter = new TexturePackerJsonImporter();
        var texturePackerProcessor = new TexturePackerProcessor();

        contentCollection.Include("Vehicles/vehicle-atlas.json", texturePackerJsonImporter, texturePackerProcessor);

        var jsonContentImporter = new JsonContentImporter();
        var jsonContentProcessor = new JsonContentProcessor
        {
            //ContentType = "WreckitLeague.ContentReaders.Vehicles.VehicleConfigurationsReader, WreckitLeague.ContentReaders"
            ContentType = $"{typeof(VehicleConfigurationsReader).FullName}, {typeof(VehicleConfigurationsReader).Assembly.FullName}"
        };

        contentCollection.Include("Vehicles/vehicle-configurations.json", jsonContentImporter, jsonContentProcessor);        

        return contentCollection;
    }
}
