using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SuperBowling
{
    /// <summary>
    /// The machine over the pin deck. A sweep bar drops in front of the pins, a table lifts
    /// the standing ones, the bar pushes the rest into the pit, and the table sets pins down.
    /// </summary>
    public class Pinsetter : MonoBehaviour
    {
        private const float TableUp = 1.2f;       // out of sight
        private const float TableGrip = 0.36f;    // cups over the pin heads
        private const float Lift = 0.32f;         // how far standing pins are raised
        private const float SweepUp = 0.75f;
        private const float SweepDown = 0.075f;
        private const float SweepFront = 17.98f;
        private const float SweepBack = 19.65f;
        private const float TableZ = 18.69f;

        /// <summary>Set above 1 to fast-forward.</summary>
        public float Speed = 1f;

        private PinSet pins;
        private BowlingAudio sound;
        private Transform table;
        private readonly Transform[] cups = new Transform[10];
        private Rigidbody sweep;
        private Coroutine running;
        private float laneX;

        public void Build(PinSet pinSet, BowlingAudio audio, float offsetX = 0f)
        {
            laneX = offsetX;
            transform.position = new Vector3(offsetX, 0f, 0f);
            pins = pinSet;
            sound = audio;

            var steel = Art.Mat(new Color(0.55f, 0.57f, 0.62f), 0.65f, 0.7f);
            var paint = Art.Mat(new Color(0.75f, 0.08f, 0.1f), 0.6f);
            var black = Art.Mat(new Color(0.05f, 0.05f, 0.06f), 0.3f);

            table = new GameObject("Pin table").transform;
            table.SetParent(transform, false);
            // Local y = 0 is the underside of the cups.
            Art.Box(table, "Deck", new Vector3(0f, 0.075f, 0f), new Vector3(1.14f, 0.05f, 0.98f), paint, false);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(table, "Shaft", new Vector3(side * 0.4f, 0.75f, 0f), new Vector3(0.05f, 1.3f, 0.05f), steel, false);
            for (int i = 0; i < 10; i++)
                cups[i] = Art.Box(table, "Cup", Vector3.zero, new Vector3(0.095f, 0.055f, 0.095f), black, false).transform;

            var bar = new GameObject("Sweep bar");
            bar.transform.SetParent(transform, false);
            Art.Box(bar.transform, "Blade", Vector3.zero, new Vector3(1.5f, 0.13f, 0.05f), steel, false);
            Art.Box(bar.transform, "Stripe", new Vector3(0f, 0f, -0.027f), new Vector3(1.5f, 0.04f, 0.005f), paint, false);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(bar.transform, "Arm", new Vector3(side * 0.73f, 0.65f, 0f), new Vector3(0.035f, 1.2f, 0.035f), steel, false);

            // Only the blade is solid, so it can push fallen pins.
            var blade = bar.AddComponent<BoxCollider>();
            blade.size = new Vector3(1.5f, 0.13f, 0.05f);
            sweep = bar.AddComponent<Rigidbody>();
            sweep.isKinematic = true;
            sweep.interpolation = RigidbodyInterpolation.Interpolate;

            Park();
        }

        /// <param name="newRack">True to clear the deck and set ten pins; false to keep the standing ones.</param>
        public void Cycle(bool newRack, System.Action done)
        {
            Abort();
            running = StartCoroutine(Run(newRack, done));
        }

        /// <summary>Stops at once and hides the machine. The caller must re-rack the pins.</summary>
        public void Abort()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            Speed = 1f;
            sound.Motor(false);
            Park();
        }

        private IEnumerator Run(bool newRack, System.Action done)
        {
            var standing = new List<int>();
            if (!newRack)
                for (int i = 0; i < 10; i++)
                    if (pins.IsStanding(i)) standing.Add(i);

            var spots = new List<Vector3>();
            foreach (int i in standing)
            {
                spots.Add(pins.PositionOf(i));
                pins.Hold(i, spots[spots.Count - 1]);
            }

            sound.Motor(true);
            sweep.gameObject.SetActive(true);
            yield return MoveSweep(SweepFront, SweepUp, SweepFront, SweepDown, 0.45f);

            if (standing.Count > 0)
            {
                ShowTable(spots);
                yield return MoveTable(TableUp, TableGrip, 0.55f, null, null);
                sound.Clack(0.25f);
                yield return MoveTable(TableGrip, TableGrip + Lift, 0.4f, standing, spots);
            }

            yield return MoveSweep(SweepFront, SweepDown, SweepBack, SweepDown, 0.95f);
            pins.RemoveAllExcept(standing);
            yield return MoveSweep(SweepBack, SweepDown, SweepFront, SweepDown, 0.65f);

            if (newRack)
            {
                for (int i = 0; i < 10; i++)
                {
                    standing.Add(i);
                    spots.Add(pins.Spot(i));
                    pins.Hold(i, pins.Spot(i) + Vector3.up * (TableUp - TableGrip));
                }
                ShowTable(spots);
                yield return MoveTable(TableUp, TableGrip, 0.9f, standing, spots);
            }
            else if (standing.Count > 0)
                yield return MoveTable(TableGrip + Lift, TableGrip, 0.45f, standing, spots);

            if (standing.Count > 0)
            {
                for (int k = 0; k < standing.Count; k++) pins.Set(standing[k], spots[k]);
                sound.Clack(0.35f);
                yield return MoveTable(TableGrip, TableUp, 0.55f, null, null);
                table.gameObject.SetActive(false);
            }

            yield return MoveSweep(SweepFront, SweepDown, SweepFront, SweepUp, 0.4f);

            running = null;
            Speed = 1f;
            sound.Motor(false);
            Park();
            done();
        }

        private void ShowTable(List<Vector3> spots)
        {
            for (int i = 0; i < 10; i++)
            {
                cups[i].gameObject.SetActive(i < spots.Count);
                if (i < spots.Count) cups[i].localPosition = new Vector3(spots[i].x - laneX, 0.0275f, spots[i].z - TableZ);
            }
            table.localPosition = new Vector3(0f, TableUp, TableZ);
            table.gameObject.SetActive(true);
        }

        /// <summary>Moves the table, carrying the given pins with it.</summary>
        private IEnumerator MoveTable(float from, float to, float seconds, List<int> carried, List<Vector3> spots)
        {
            float t = 0f;
            while (t < 1f)
            {
                yield return new WaitForFixedUpdate();
                t = Mathf.Min(1f, t + Time.fixedDeltaTime * Speed / seconds);
                float y = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                table.localPosition = new Vector3(0f, y, TableZ);
                if (carried == null) continue;
                for (int k = 0; k < carried.Count; k++)
                    pins.Carry(carried[k], spots[k] + Vector3.up * Mathf.Max(0f, y - TableGrip));
            }
        }

        private IEnumerator MoveSweep(float fromZ, float fromY, float toZ, float toY, float seconds)
        {
            float t = 0f;
            while (t < 1f)
            {
                yield return new WaitForFixedUpdate();
                t = Mathf.Min(1f, t + Time.fixedDeltaTime * Speed / seconds);
                float s = Mathf.SmoothStep(0f, 1f, t);
                sweep.MovePosition(new Vector3(laneX, Mathf.Lerp(fromY, toY, s), Mathf.Lerp(fromZ, toZ, s)));
            }
        }

        private void Park()
        {
            table.gameObject.SetActive(false);
            var rest = new Vector3(laneX, SweepUp, SweepFront);
            sweep.position = rest;
            sweep.transform.position = rest;
            sweep.gameObject.SetActive(false);
        }
    }
}
