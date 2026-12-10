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
using WreckitLeague.ContentReaders.Obstacles;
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

        // Include the tilesets.
        var tilesetImporter = new TilemapTilesetImporter();
        var tilesetProcessor = new TilemapTilesetProcessor();

        contentCollection.Include("Maps/Test/test-tileset.tsx", tilesetImporter, tilesetProcessor);

        // Include the tilemaps.
        var tiledMapImporter = new TiledTilemapImporter();
        var tiledMapProcessor = new TilemapProcessor();

        contentCollection.Include<WildcardRule>("Maps/Test/*.tmx", tiledMapImporter, tiledMapProcessor);

        // We'll need some custom importers and processors to handle the vehicle configurations and texture atlas.
        var texturePackerJsonImporter = new TexturePackerJsonImporter();
        var texturePackerProcessor = new TexturePackerProcessor();
        var jsonContentImporter = new JsonContentImporter();

        // Include the vehicle textures and atlas. The texture atlas is a JSON file that describes how
        // the individual vehicle textures are packed into a single texture.
        contentCollection.Include("Vehicles/vehicle-textures.png");
        contentCollection.Include("Vehicles/vehicle-atlas.json", texturePackerJsonImporter, texturePackerProcessor);

        var vehicleConfigurationJsonContentProcessor = new JsonContentProcessor
        {
            ContentType = $"{typeof(VehicleConfigurationsReader).FullName}, {typeof(VehicleConfigurationsReader).Assembly.FullName}"
        };

        contentCollection.Include("Vehicles/vehicle-configurations.json", jsonContentImporter, vehicleConfigurationJsonContentProcessor);

        // Include the obstacle textures and atlas. The texture atlas is a JSON file that describes how
        // the individual obstacle textures are packed into a single texture.
        contentCollection.Include("Obstacles/obstacle-textures.png");
        contentCollection.Include("Obstacles/obstacle-atlas.json", texturePackerJsonImporter, texturePackerProcessor);

        var obstacleConfigurationJsonContentProcessor = new JsonContentProcessor
        {
            ContentType = $"{typeof(ObstacleConfigurationsReader).FullName}, {typeof(ObstacleConfigurationsReader).Assembly.FullName}"
        };

        contentCollection.Include("Obstacles/obstacle-configurations.json", jsonContentImporter, obstacleConfigurationJsonContentProcessor);

        // Include the water textures and atlas. The texture atlas is a JSON file that describes how
        // the individual water textures are packed into a single texture.
        contentCollection.Include("Water/water-textures.png");
        contentCollection.Include("Water/water-atlas.json", texturePackerJsonImporter, texturePackerProcessor);

        // Done...
        return contentCollection;
    }
}
