using System;
using UnityEngine;

namespace RPGClone.Characters
{
    // All distances are horizontal. Elevation is sampled from the same terrain on each peer.
    public sealed class MMOPatrolRoute
    {
        public readonly struct Stop
        {
            public readonly Vector2 Point;
            public readonly Vector2 LookAt;
            public readonly float Seconds;

            public Stop(float x, float z, float seconds = 0, float faceX = 0, float faceZ = 0)
            {
                Point = new Vector2(x, z);
                LookAt = new Vector2(faceX, faceZ);
                Seconds = seconds;
            }
        }

        private readonly Stop[] stops;
        private readonly double[] arrivals;
        public double Duration => arrivals[stops.Length];

        public MMOPatrolRoute(float speed, params Stop[] stops)
        {
            if (stops.Length < 2 || speed <= 0) throw new ArgumentException("Invalid patrol route");
            this.stops = stops;
            arrivals = new double[stops.Length + 1];
            for (int i = 0; i < stops.Length; i++)
            {
                float distance = Vector2.Distance(stops[i].Point, stops[(i + 1) % stops.Length].Point);
                if (distance < .01f) throw new ArgumentException("Duplicate patrol waypoint");
                arrivals[i + 1] = arrivals[i] + stops[i].Seconds + distance / speed;
            }
        }

        public Vector2 Sample(double elapsed, out Vector2 facing)
        {
            double time = elapsed % Duration;
            if (time < 0) time += Duration;
            int i = Array.BinarySearch(arrivals, time);
            if (i < 0) i = ~i - 1;
            Stop stop = stops[i];
            double depart = arrivals[i] + stop.Seconds;
            Vector2 next = stops[(i + 1) % stops.Length].Point;
            facing = next - stop.Point;
            if (time < depart)
            {
                // Turn back toward the street just before setting off.
                if (time < depart - .65) facing = stop.LookAt - stop.Point;
                return stop.Point;
            }

            return Vector2.Lerp(stop.Point, next, (float)((time - depart) / (arrivals[i + 1] - depart)));
        }
    }
}
