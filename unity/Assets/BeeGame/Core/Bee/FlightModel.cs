using System;

namespace BeeGame.Core
{
    public enum FlightMode
    {
        /// <summary>Standing on a surface (flower, comb, ground).</summary>
        Landed,
        /// <summary>Warming up flight muscles before take-off.</summary>
        WarmingUp,
        /// <summary>Normal powered flight.</summary>
        Flying,
        /// <summary>No lift (too cold or out of energy): falls with air drag.</summary>
        Falling
    }

    /// <summary>Player intent for one simulation step. All axes are -1..1.</summary>
    public struct FlightInput
    {
        /// <summary>-1 = turn left, +1 = turn right.</summary>
        public float Turn;
        /// <summary>+1 = full forward speed, 0 = hover, -1 = drift backwards.</summary>
        public float Throttle;
        /// <summary>+1 = climb, -1 = descend.</summary>
        public float Climb;
        /// <summary>True = stay in the air / take off. False = land at the next surface.</summary>
        public bool WantsToFly;

        public static FlightInput Hover => new FlightInput { WantsToFly = true };
    }

    /// <summary>
    /// Bee flight model (no engine physics). Tuned to real honeybee performance:
    /// top speed, climb rate, agility and turn rate all drop as the load grows.
    /// Wind moves the air the bee flies in, so ground speed = air velocity + wind.
    /// Collisions are handled by the engine layer, which calls <see cref="Land"/> or <see cref="ResolveContact"/>.
    /// </summary>
    public sealed class FlightModel
    {
        public Vec3 Position;
        /// <summary>Velocity relative to the ground (m/s).</summary>
        public Vec3 Velocity;
        /// <summary>Heading in radians, 0 = north, clockwise.</summary>
        public float Heading;
        public FlightMode Mode { get; private set; } = FlightMode.Landed;

        /// <summary>Velocity relative to the air from the last step.</summary>
        public Vec3 AirVelocity { get; private set; }

        public FlightModel(Vec3 position, float heading = 0f)
        {
            Position = position;
            Heading = heading;
        }

        public float GroundSpeed => Velocity.Length;
        public float AirSpeed => AirVelocity.Length;
        public float ClimbRate => Velocity.Y;
        public bool IsAirborne => Mode == FlightMode.Flying || Mode == FlightMode.Falling;

        /// <summary>Load as a fraction of body mass (0 = empty, ~0.8 = fully loaded).</summary>
        public static float LoadRatio(float loadMg) => MathF.Max(0f, loadMg) / BeeConstants.BodyMassMg;

        public static float MaxSpeedFor(float loadMg) =>
            BeeConstants.MaxAirSpeed * MathF.Max(0.4f, 1f - 0.4f * LoadRatio(loadMg));

        public static float MaxClimbFor(float loadMg) =>
            BeeConstants.MaxClimbRate * MathF.Max(0.25f, 1f - 0.6f * LoadRatio(loadMg));

        public static float MaxAccelFor(float loadMg) =>
            BeeConstants.MaxAcceleration / (1f + LoadRatio(loadMg));

        public static float TurnRateFor(float loadMg) =>
            BeeConstants.TurnRate / (1f + 0.5f * LoadRatio(loadMg));

        public void SetWarmingUp()
        {
            if (Mode == FlightMode.Landed) Mode = FlightMode.WarmingUp;
        }

        public void CancelWarmUp()
        {
            if (Mode == FlightMode.WarmingUp) Mode = FlightMode.Landed;
        }

        public void TakeOff()
        {
            if (Mode == FlightMode.Landed || Mode == FlightMode.WarmingUp)
            {
                Mode = FlightMode.Flying;
                Velocity = new Vec3(0f, 0.3f, 0f);
            }
        }

        /// <summary>Switches to falling (no lift). Recovers automatically when lift returns.</summary>
        public void LoseLift()
        {
            if (Mode == FlightMode.Flying) Mode = FlightMode.Falling;
        }

        public void RegainLift()
        {
            if (Mode == FlightMode.Falling) Mode = FlightMode.Flying;
        }

        /// <summary>Stops on a surface at <paramref name="position"/>.</summary>
        public void Land(Vec3 position)
        {
            Position = position;
            Velocity = Vec3.Zero;
            AirVelocity = Vec3.Zero;
            Mode = FlightMode.Landed;
        }

        /// <summary>Removes the velocity component going into a surface (sliding along it).</summary>
        public void ResolveContact(Vec3 surfaceNormal)
        {
            Vec3 n = surfaceNormal.Normalized;
            float into = Vec3.Dot(Velocity, n);
            if (into < 0f) Velocity -= n * into;
        }

        /// <summary>Advances the flight by <paramref name="dt"/> seconds.</summary>
        public void Step(float dt, FlightInput input, Vec3 wind, float loadMg)
        {
            if (dt <= 0f) return;

            switch (Mode)
            {
                case FlightMode.Landed:
                case FlightMode.WarmingUp:
                    Velocity = Vec3.Zero;
                    AirVelocity = Vec3.Zero;
                    Heading = BeeMath.WrapAngle(Heading + BeeMath.Clamp(input.Turn, -1f, 1f) * TurnRateFor(loadMg) * 0.5f * dt);
                    return;

                case FlightMode.Falling:
                {
                    // Gravity plus linear air drag toward the wind's velocity.
                    float drag = BeeConstants.Gravity / BeeConstants.TerminalFallSpeed;
                    Vec3 air = Velocity - wind;
                    Vec3 accel = new Vec3(0f, -BeeConstants.Gravity, 0f) - air * drag;
                    Velocity += accel * dt;
                    AirVelocity = Velocity - wind;
                    Position += Velocity * dt;
                    return;
                }

                case FlightMode.Flying:
                {
                    float turn = BeeMath.Clamp(input.Turn, -1f, 1f);
                    Heading = BeeMath.WrapAngle(Heading + turn * TurnRateFor(loadMg) * dt);

                    float throttle = BeeMath.Clamp(input.Throttle, -1f, 1f);
                    float forwardSpeed = throttle >= 0f
                        ? throttle * MaxSpeedFor(loadMg)
                        : throttle * BeeConstants.MaxBackSpeed;

                    float climb = input.WantsToFly
                        ? BeeMath.Clamp(input.Climb, -1f, 1f) * MaxClimbFor(loadMg)
                        : -BeeConstants.LandingDescentRate;

                    Vec3 desiredAir = Vec3.FromHeading(Heading) * forwardSpeed + new Vec3(0f, climb, 0f);
                    Vec3 currentAir = Velocity - wind;
                    Vec3 change = (desiredAir - currentAir).ClampLength(MaxAccelFor(loadMg) * dt);
                    AirVelocity = currentAir + change;
                    Velocity = AirVelocity + wind;
                    Position += Velocity * dt;
                    return;
                }
            }
        }
    }
}
