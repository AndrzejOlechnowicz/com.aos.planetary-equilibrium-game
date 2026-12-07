using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodependantModules.Simulation
{
    /// <summary>
    /// PlanetState: authoritative snapshot stored as an array of floats.
    /// - All state variables are stored in Values[] so adding new variables is a schema operation only.
    /// - SimulationCore and modules operate by index (use a separate StateSchema to map names to indices).
    /// </summary>
    [Serializable]
    public class SystemState : IEquatable<SystemState>
    {
        public float DeltaTime => dT;
        public double Time => time;
        public int Step => step;

        private float[] values; // length == stateCount

        // meta
        private double time;
        private float dT;
        private int step;

        public SystemState(int stateCount, double time = 0.0, float dt = 0.02f, int step = 0)
        {
            if (stateCount <= 0) throw new ArgumentException("stateCount must be > 0");
            values = new float[stateCount];
            this.time = time;
            dT = dt;
            this.step = step;
        }

        public SystemState(float[] values, double time = 0.0, float dt = 0.02f, int step = 0)
        {
            this.values = new float[values.Length];

            for (int i = 0; i < values.Length; i++)
            {
                this.values[i] = values[i];
            }
            this.time = time;
            dT = dt;
            this.step = step;
        }

        public SystemState(SystemState state)
        {
            new SystemState(state.values, state.Time, state.DeltaTime, state.Step);
        }

        public int Length => values?.Length ?? 0;
        public float Get(int index)
        {
            if (index < 0 || index >= values.Length)
                return 0;

            return values[index];
        }
        public SystemState WithValues(float[] values)
        {
            return Copy(values);
        }

        public bool Equals(SystemState other)
        {
            if (ReferenceEquals(null, other))
                return false;

            if (ReferenceEquals(this, other))
                return true;

            if (time != other.time ||
                dT != other.dT ||
                step != other.step)
                return false;

            if (values == null || other.values == null)
                return values == other.values;

            if (values.Length != other.values.Length)
                return false;

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] != other.values[i])
                    return false;
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as SystemState);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();

            hash.Add(time);
            hash.Add(dT);
            hash.Add(step);

            if (values != null)
            {
                foreach (var value in values)
                    hash.Add(value);
            }

            return hash.ToHashCode();
        }

        public static bool operator ==(SystemState left, SystemState right)
        {
            return EqualityComparer<SystemState>.Default.Equals(left, right);
        }

        public static bool operator !=(SystemState left, SystemState right)
        {
            return !(left == right);
        }

        /// <summary>
        /// Apply an additive impulse to a single state index. The modified state variable is clamped to [0,1]
        /// </summary>
        public SystemState WithImpulse(int index, float magnitude)
        {
            float[] values = new float[this.values.Length];

            for (int i = 0; i < this.values.Length; i++)
                values[i] = this.values[i];

            values[index] = Mathf.Clamp01(values[index] + magnitude);

            return Copy(values: values);
        }

        /// <summary>
        /// Clamp all core variables to [0,1].
        /// </summary>
        public SystemState Clamped()
        {
            float[] values = new float[this.values.Length];

            for (int i = 0; i < this.values.Length; i++)
                values[i] = Mathf.Clamp01(this.values[i]);

            return Copy(values: values);
        }

        public SystemState WithTime(double time, int step, float dt)
        {
            return Copy(time: time, step: step, dt: dt);
        }

        private SystemState Copy(float[] values = null, double? time = null, float? dt = null, int? step = null)
        {
            return new SystemState(
                values ?? (float[])this.values.Clone(),
                time ?? this.time,
                dt ?? dT,
                step ?? this.step);
        }
    }
}
