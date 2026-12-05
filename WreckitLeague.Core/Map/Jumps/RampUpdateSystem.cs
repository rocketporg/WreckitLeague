using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Tilemaps;
using nkast.Aether.Physics2D.Collision;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;
using System;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Sprites;

namespace WreckitLeague.Core.Map.Jumps;

/// <summary>
/// Update system for ramps and jumping off them. This system is responsible for creating 
/// ramps, detecting when entities enter/exit ramps, and applying the appropriate physics 
/// and visual effects when jumping off ramps.
/// 
/// Features:
/// 
/// - Ramps facing each direction of compass N/S/E/W - DONE
/// - Vehicles can only enter ramps from the correct side - DONE
/// - Jumping off ramps creates shadows under the vehicle - DONE
/// - Jump sound
/// - Landing sound
/// - Moving up a ramp, then downwards from a jump alters the vehicle sprite's shape to simulate moving up/down
/// - Smoke/sparks when landing
/// - Temporarily stop steering during flight, car can still steer, but it only rotates the car
/// - Landing on an enemy causes damage to the enemy but not you
/// </summary>
internal class RampUpdateSystem(MapService mapService, PhysicsService physicsService) : EntityUpdateSystem(Aspect.All(
    typeof(RampCollisionComponent)))
{
    private const float JumpGravityStrength = 1.6f;
    private const float RampSteepnessFactor = 0.085f;
    private const float ShadowPixelOffset = 30f;

    private bool _clearedRampStates;
    private ComponentMapper<JumpComponent> _jumpMapper = default!;
    private ComponentMapper<RampCollisionComponent> _rampCollisionMapper = default!;
    private ComponentMapper<SpriteShadowComponent> _spriteShadowMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers
        _jumpMapper = mapperService.GetMapper<JumpComponent>();
        _rampCollisionMapper = mapperService.GetMapper<RampCollisionComponent>();
        _spriteShadowMapper = mapperService.GetMapper<SpriteShadowComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();

        // Subscribe to the ContactManager PreSolve once for this system so we can
        // control physics interactions for ramps. Subscribing per-ramp causes
        // duplicate handlers across level reloads which can lead to incorrect
        // behaviour, so instead we unsubscribe first, then subscribe once for
        // this system.
        physicsService.World.ContactManager.PreSolve -= OnPreSolveRampContact;
        physicsService.World.ContactManager.PreSolve += OnPreSolveRampContact;

        // Create each ramp defined in the current map.
        foreach (var ramp in mapService.JumpCollisionObjects)
            CreateRamp(ramp);
    }

    public override void Update(GameTime gameTime)
    {
        // Ensure any lingering ramp collision state from a previous level is cleared
        // once when the system starts updating in a newly loaded world. This fixes a
        // case where entities that were on ramps in an earlier level still had their
        // RampCollisionComponent.CollidingWithRamp set when the ramps were removed,
        // causing subsequent ramp contacts to be incorrectly disabled.
        if (!_clearedRampStates)
        {
            foreach (var entityId in ActiveEntities)
            {
                var rampCollisionComponent = _rampCollisionMapper.Get(entityId);
                rampCollisionComponent.CollidingWithRamp = null;
                rampCollisionComponent.PositionInsideTheRamp = null;
            }

            _clearedRampStates = true;
        }

        var deltaTime = gameTime.GetElapsedSeconds();

        foreach (var entityId in ActiveEntities)
        {
            // Get components.
            var jumpComponent = _jumpMapper.Get(entityId);
            var rampCollisionComponent = _rampCollisionMapper.Get(entityId);
            var spriteShadowComponent = _spriteShadowMapper.Get(entityId);
            var transformComponent = _transformMapper.Get(entityId);

            // If this entity is on a ramp...
            if (rampCollisionComponent.CollidingWithRamp is not null
                && rampCollisionComponent.PositionInsideTheRamp is not null)
            {
                // Get the entities position inside the ramp.
                var positionInsideTheRamp = GetAdjustedPositionInsideTheRamp(
                    physicsService.ToSimUnits(transformComponent.Position),
                    rampCollisionComponent.CollidingWithRamp.Rectangle.Position,
                    rampCollisionComponent.PositionInsideTheRamp.Value);

                // Now get the depth of the ramp at the point we're at inside it.
                var rampDepthAtCurrentPosition = GetRampDepthAtPositionInsideTheRamp(
                    rampCollisionComponent.CollidingWithRamp,
                    positionInsideTheRamp);

                // Scale up the entity on the ramp as it moves up the ramp. So this
                // gives the impression of the vehicle getting bigger the higher up
                // on the ramp it gets...
                transformComponent.Scale = new Vector2(1 + (rampDepthAtCurrentPosition * RampSteepnessFactor));
            }

            // If the entity is currently jumping...
            if (jumpComponent.HeightOffTheGround > 0)
            {
                // We gradually bring them back down to earth...
                jumpComponent.HeightOffTheGround -= JumpGravityStrength * deltaTime;

                // Reset to 0 if we've landed...
                if (jumpComponent.HeightOffTheGround < 0)
                    jumpComponent.HeightOffTheGround = 0;

                // Scale the entity during the jump and set the shadow offset. This gives
                // the impression of the vehicle getting bigger as it jumps higher, and the
                // shadow further away from the vehicle as it gets higher.
                transformComponent.Scale = new Vector2(1 + jumpComponent.HeightOffTheGround);
                spriteShadowComponent.Offset = new Vector2(jumpComponent.HeightOffTheGround, jumpComponent.HeightOffTheGround) * ShadowPixelOffset;
            }
        }
    }

    /// <summary>
    /// Classifies which side of a rectangle was approached by using the contact normal.
    /// </summary>
    /// <param name="rectBody">The ramp or rectangle body whose local sides define the result.</param>
    /// <param name="worldNormal">The contact normal expressed in world coordinates.</param>
    /// <returns>The side of the rectangle from which entry occurred.</returns>
    private static SideOfEntry ClassifySideOfEntryFromNormal(Body rectBody, Vector2 worldNormal)
    {
        // A normal is perpendicular to the collision surface and indicates its
        // orientation. Comparing the normal with the rectangle's axes identifies
        // which side faces the approaching body.

        // World coordinates rotate with the rectangle, so convert the normal to
        // rectangle-local coordinates. Using the inverse of the rectangle's
        // rotation puts left/right on local X and top/bottom on local Y.
        var inv = Matrix.CreateRotationZ(-rectBody.Rotation);
        var localNormal = Vector2.TransformNormal(worldNormal, inv);

        // The component with the greater magnitude identifies the dominant side
        // of the collision. A normal aligned mostly with local X indicates entry
        // from left or right; one aligned mostly with local Y indicates entry from
        // top or bottom. This approach works because a normal is axis-independent
        // and therefore remains meaningful after rotating and translating the ramp.
        var ax = Math.Abs(localNormal.X);
        var ay = Math.Abs(localNormal.Y);

        if (ax > ay)
            // The normal is mostly horizontal, so entry is from left or right. So a
            // negative X normal indicates entry from the right, and a positive X normal
            // indicates entry from the left.
            return localNormal.X < 0 ? SideOfEntry.Right : SideOfEntry.Left;

        if (ay > 0f)
            // The normal is mostly vertical, so entry is from top or bottom. So a
            // negative Y normal indicates entry from the bottom, and a positive Y
            // normal indicates entry from the top.
            return localNormal.Y < 0 ? SideOfEntry.Bottom : SideOfEntry.Top;

        // A zero normal has no direction and thus cannot identify an entry side. In
        // these cases we probably need to handle the collision differently in the
        // calling code, so for now we return Unknown to indicate that the entry
        // side could not be determined.
        return SideOfEntry.Unknown;
    }

    /// <summary>
    /// Create a ramp as a physical body and returns the created physical body.
    /// </summary>
    /// <param name="ramp">The ramp details to create the physical body.</param>
    /// <returns>A physical body representing the ramp.</returns>
    private Body CreateRamp(TilemapObject ramp)
    {
        // Dynamic body to "sense" overlaps.
        var rampWidth = physicsService.ToSimUnits(ramp.Bounds.Width);
        var rampHeight = physicsService.ToSimUnits(ramp.Bounds.Height);
        var rampPosition = physicsService.ToSimUnits(ramp.Position);

        // Create a body for the ramp. Note that the origin is the centre of the ramp, so we
        // need to use theoffset the position by half the width/height to get the correct
        // position in the physics world.
        var originOffset = new Vector2(rampWidth / 2, rampHeight / 2);
        var rampBody = physicsService.World.CreateBody(rampPosition + originOffset);

        // Could also be Kinematic/Dynamic depending on your use.
        rampBody.BodyType = BodyType.Static;

        // Now attach a rectangle fixture to the body to represent the ramp in the physics world.
        var rampFixture = rampBody.CreateRectangle(
            width: rampWidth,
            height: rampHeight,
            density: 1f,
            offset: Vector2.Zero);

        // Save the ramp details in the fixtures tag for later use/reference! We can use this
        // in the collision handlers to determine details about the ramp the entity is colliding with.
        rampFixture.Tag = new Ramp
        {
            // Each ramp is defined in the Tiled map with a class of North/South/East/West, so
            // we can use that to determine the ramp type...
            RampType = ramp.Class.ToLower() switch
            {
                "north" => RampType.North,
                "south" => RampType.South,
                "west" => RampType.West,
                "east" => RampType.East,
                _ => RampType.Unknown
            },

            // Ramps are defined in the Tiled map as rectangles, so we can use that to
            // determine the ramp's rectangle for collision detection in the physics world...
            Rectangle = new RectangleF
            {
                X = physicsService.ToSimUnits(ramp.Position.X),
                Y = physicsService.ToSimUnits(ramp.Position.Y),
                Width = rampWidth,
                Height = rampHeight
            }
        };

        // Set the fixture's category (what this fixture *is*) and
        // which categories it should collide with. By default, the
        // fixture will collide with all categories, except for the
        // upper level objects, which are above the ground level and
        // should not collide with ramps.
        rampFixture.CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
        rampFixture.CollidesWith = Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;

        // Register for collision/separation event handlers for this ramp
        // fixture (sensor) so we can determine when entities enter/exit
        // the ramp and from which direction they entered the ramp. Since
        // entering a ramp from the wrong direction should cause a physical
        // collision, but not from the correct direction.
        rampFixture.OnCollision += OnCollisionWithRamp;
        rampFixture.OnSeparation += OnSeparationFromRamp;

        return rampBody;
    }

    /// <summary>
    /// Get's a adjusted/translated the position of the entity inside the ramp, from local 
    /// coordinates (where hx and hy are half width/height values of the ramp). To offset 
    /// coordinates, So...
    /// 
    /// From:
    ///  -hx to +hx
    ///  -hy to +hy
    ///  
    /// To:
    ///  0 to full height of the ramp
    ///  0 to full width of the ramp
    /// </summary>
    /// <param name="entityPosition">Entity position in the physics simulation.</param>
    /// <param name="rampPosition">Ramps position in the physics simulation.</param>
    /// <param name="positionInsideTheRamp">The relative position of the entity inside the ramp.</param>
    /// <returns>Position inside the ramp.</returns>
    private static Vector2 GetAdjustedPositionInsideTheRamp(Vector2 entityPosition, Vector2 rampPosition, Vector2 positionInsideTheRamp)
    {
        var relative = entityPosition - rampPosition;
        return relative + positionInsideTheRamp;
    }

    /// <summary>
    /// Depending on the type of ramp (e.g. high end is north, or high end is south, etc...). The height
    /// at the position inside the ramp will be different. For example, a northern facing ramp, the bottom 
    /// of the ramp will be at depth 0, but the top of the ramp will be the highest point on the ramp. Note
    /// that the opposite is true for a southern facing ramp. Same again for east/west facing ramps...
    /// </summary>
    /// <param name="ramp">The ramp.</param>
    /// <param name="positionInsideTheRamp">The local position inside the ramp to check.</param>
    /// <returns>A float containing the depth of the ramp at the specified position inside the ramp.</returns>    
    private static float GetRampDepthAtPositionInsideTheRamp(Ramp ramp, Vector2 positionInsideTheRamp)
    {
        return ramp.RampType switch
        {
            RampType.North => (ramp.Rectangle.Height * 2) - positionInsideTheRamp.Y,
            RampType.South => ramp.Rectangle.Height + positionInsideTheRamp.Y,
            RampType.West => (ramp.Rectangle.Width * 2) - positionInsideTheRamp.X,
            RampType.East => ramp.Rectangle.Width + positionInsideTheRamp.X,
            _ => 0
        };
    }

    /// <summary>
    /// Checks if the other body has entered the ramp from the correct direction.
    /// </summary>
    /// <param name="rampFixture">The ramp physics fixtureto check.</param>
    /// <param name="other">The other body entering the ramp.</param>
    /// <param name="contact">The physical contact details between the ramp and body.</param>
    /// <param name="ramp">The ramp itself.</param>
    /// <returns>True if the body entered the ramp from the correct direction, otherwise false.</returns>
    private static bool HasEnteredRampFromCorrectDirection(Fixture rampFixture, Fixture other, Contact contact, Ramp ramp)
    {
        // The contact normal is the direction perpendicular to the colliding
        // ramp surface. Use it to determine which side of the ramp the vehicle
        // approached, so the ramp can allow valid entry while treating the other
        // sides as a physical collision.
        contact.GetWorldManifold(out var normal, out var points);
        var sideEntry = ClassifySideOfEntryFromNormal(rampFixture.Body, normal);

        // You can only enter a northern facing ramp from the bottom.
        if (ramp.RampType == RampType.North && sideEntry == SideOfEntry.Bottom)
            return true;

        // You can only enter a southern facing ramp from the top.
        if (ramp.RampType == RampType.South && sideEntry == SideOfEntry.Top)
            return true;

        // You can only enter an eastern facing ramp from the left.
        if (ramp.RampType == RampType.East && sideEntry == SideOfEntry.Left)
            return true;

        // You can only enter a western facing ramp from the right.
        if (ramp.RampType == RampType.West && sideEntry == SideOfEntry.Right)
            return true;

        // If we're here, then the body has entered the ramp from the wrong
        // side, so return false.
        return false;
    }

    /// <summary>
    /// Called after the OnCollision event to pre-solve the contact, here we decide if we
    /// need to disable physics reactions or not depending on if a body has entered a
    /// ramp from the wrong direction. 
    /// </summary>
    /// <param name="contact">The contact involved in the collision.</param>
    /// <param name="oldManifold">The old manifold for the contact.</param>
    private void OnPreSolveRampContact(Contact contact, ref Manifold oldManifold)
    {
        if (!contact.IsTouching)
            return;

        if (contact.Manifold.PointCount == 0)
            return;

        // Start with null values for the ramp, body tag and fixtures involved
        // in the contact. We'll populate these if the contact is for a ramp, otherwise
        // we'll skip this contact.
        Ramp? ramp = null;
        RigidBodyTag? otherBodyTag = null;
        Fixture? rampFixture = null;
        Fixture? otherFixture = null;

        // First lets check if either of the fixtures in the contact represents a ramp or not...
        if (contact.FixtureA.Tag is Ramp)
        {
            // Get the ramp body...
            rampFixture = contact.FixtureA;
            ramp = rampFixture.Tag as Ramp;

            // ...and the other body involved in the contact (which
            // is the one colliding with the ramp). This is likely to
            // be a vehicle, but could be any other entity that has a
            // physics body, such as a box or cone etc...
            otherFixture = contact.FixtureB;
            otherBodyTag = otherFixture.Body.Tag as RigidBodyTag;
        }
        else if (contact.FixtureB.Tag is Ramp)
        {
            // Get the ramp body...
            rampFixture = contact.FixtureB;
            ramp = rampFixture.Tag as Ramp;

            // ...and the other body involved in the contact (which
            // is the one colliding with the ramp). This is likely to
            // be a vehicle, but could be any other entity that has a
            // physics body, such as a box or cone etc...
            otherFixture = contact.FixtureA;
            otherBodyTag = otherFixture.Body.Tag as RigidBodyTag;
        }

        // Skip if this contact isn't for a ramp...
        if (ramp is null || otherBodyTag is null || rampFixture is null || otherFixture is null) return;

        // Ok, this IS a ramp collision, so lets get some details about the entity/body
        // that is involved in the contact...
        var rampCollisionComponent = _rampCollisionMapper.Get(otherBodyTag.ParentEntity.Id);

        // If we check if the 'CollidingWithRamp' is still null, then this means
        // its the first contact in the collision...
        if (rampCollisionComponent.CollidingWithRamp is null)
        {
            // Check that the body has not 'tried' to enter the ramp from the wrong side. If they
            // have, then return true and let the ramp react 'physically' to the collision.
            if (!HasEnteredRampFromCorrectDirection(rampFixture, otherFixture, contact, ramp))
            {
                // The entity has entered the ramp from the WRONG side, so enable physics
                // for this first collision...
                contact.Enabled = true;
                return;
            }

            // If we're here, then the object has entered the ramp from the correct
            // direction. So we can now save the details of the ramp we're colliding with...
            rampCollisionComponent.CollidingWithRamp = ramp;
        }

        // The body has entered the ramp from the correct side, so we need to disable
        // physics interactions for this contact for this step. If we didn't, the body would
        // react physically to the ramp and just 'bump' against it instead of smoothly moving
        // up the ramp...
        contact.Enabled = false;
    }

    /// <summary>
    /// This is called only once when a body collides with the ramp. In here
    /// we determine where the body first entered the ramp sensor.
    /// </summary>
    /// <param name="sensor">The ramp 'sensor'.</param>
    /// <param name="other">The body colliding with the ramp.</param>
    /// <param name="contact">Contact details for the collision.</param>
    /// <returns>Return value is ignored for a sensor, either true or false is fine, but by convention this will return true.</returns>
    private bool OnCollisionWithRamp(Fixture sensor, Fixture other, Contact contact)
    {
        // Don't bother if the body tag hasn't been set correctly...
        if (other.Body.Tag is not RigidBodyTag bodyTag) return false;

        // Get ramp details from the sensor tag, if none, then just return...
        if (sensor.Tag is not Ramp ramp) return false;

        // Ok, if we're here then a body is colliding with the ramp, so lets
        // get the half width and half height of the ramp rectangle for clamping
        float hx = ramp.Rectangle.Width * 0.5f, hy = ramp.Rectangle.Height * 0.5f;

        // Project other body's center into sensor-local and clamp to the rect of the ramp/sensor...
        var centerWorld = other.Body.Position;
        var centerLocal = sensor.Body.GetLocalPoint(ref centerWorld);

        // Now we've got the local position (in terms of the ramp) where the colliding
        // body entered the ramp 'sensor'...
        var localPositionWhereBodyEnteredTheRamp = new Vector2(
            MathHelper.Clamp(centerLocal.X, -hx, hx),
            MathHelper.Clamp(centerLocal.Y, -hy, hy)
        );

        // Save the position inside the ramp for this collision.
        var rampCollisionComponent = _rampCollisionMapper.Get(bodyTag.ParentEntity.Id);
        rampCollisionComponent.PositionInsideTheRamp = localPositionWhereBodyEnteredTheRamp;

        return true;
    }

    /// <summary>
    /// This event is called when the body which collided with the ramp exits
    /// the ramp. Here we just 'reset' the colliding entities ramp collision
    /// component details to indicate the collision/overlap with the ramp has finished.
    /// </summary>
    /// <param name="rampFixutre">The ramp fixture.</param>
    /// <param name="other">The body colliding with the ramp.</param>
    /// <param name="contact">Contact details for the collision.</param>
    private void OnSeparationFromRamp(Fixture rampFixutre, Fixture other, Contact contact)
    {
        // Return if the body tag is not populated (this shouldn't reallyhappen, but
        // just incase its not been set correctly when the body was first created).
        if (other.Body.Tag is not RigidBodyTag bodyTag)
            return;

        // Get component for ramp collision from the entity...
        var rampCollisionComponent = _rampCollisionMapper.Get(bodyTag.ParentEntity.Id);

        // Check if this separation has occurred after the body has been on a ramp...
        if (rampCollisionComponent.CollidingWithRamp is not null)
        {
            // Yes, the body was on a ramp, so we'll set the jump component now
            // that it has exited the ramp (i.e. jumped off it ;-)            
            var jumpComponent = _jumpMapper.Get(bodyTag.ParentEntity.Id);
            var transformComponent = _transformMapper.Get(bodyTag.ParentEntity.Id);

            jumpComponent.HeightOffTheGround = transformComponent.Scale.Y * 0.5f;
        }

        // Lastly, reset the ramp collision details to indicate there is
        // currently NO collision between this entity and a ramp...
        rampCollisionComponent.CollidingWithRamp = null;
        rampCollisionComponent.PositionInsideTheRamp = null;
    }
}
