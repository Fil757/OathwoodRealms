using System;
using UnityEngine;

namespace TCG
{
    // All artwork is authored on MainBoard. Only the occupied seats follow the normal formation.
    [DisallowMultipleComponent]
    public sealed class BoardInlay : MonoBehaviour
    {
        [SerializeField] private Transform nearFigures, farFigures;
        [SerializeField] private Seat[] nearSeats, farSeats;

        [Serializable]
        private sealed class Seat
        {
            public MeshRenderer mesh;
            [Tooltip("Referenzpunkt am Figurenfuß bei voller Reihe, im lokalen Raum von MainBoard.")]
            public Vector3 fullRankFoot;
            [NonSerialized] public Display_Figure occupant;
            [NonSerialized] public RectTransform shadow;
            [NonSerialized] public Vector3 restingFoot, appliedOffset;
        }

        private readonly Display_Figure[] living = new Display_Figure[3];

        private void LateUpdate()
        {
            Align(nearFigures, nearSeats);
            Align(farFigures, farSeats);
        }

        private void Align(Transform rank, Seat[] seats)
        {
            if (!rank || seats == null || seats.Length != living.Length) return;
            int count = 0;
            for (int i = 0; i < rank.childCount && count < living.Length; i++)
            {
                var child = rank.GetChild(i);
                if (child.gameObject.activeInHierarchy && child.TryGetComponent(out Display_Figure figure) && figure.FIGURE_HEALTH > 0)
                    living[count++] = figure;
            }

            // Keep the centre socket for a single figure and the two outside sockets for a pair.
            for (int i = 0; i < seats.Length; i++)
            {
                var seat = seats[i];
                if (seat == null || !seat.mesh) continue;
                var figure = count switch
                {
                    3 => living[i],
                    2 when i != 1 => living[i / 2],
                    1 when i == 1 => living[0],
                    _ => null
                };
                if (seat.occupant != figure || (figure && !seat.shadow))
                {
                    seat.occupant = figure;
                    seat.shadow = figure ? figure.transform.Find("Model/ContactShadow") as RectTransform : null;
                    if (seat.shadow) seat.restingFoot = RestingFoot(figure, seat.shadow);
                }
                seat.mesh.forceRenderingOff = !figure || !seat.shadow;
                if (seat.mesh.forceRenderingOff) { Offset(seat, Vector3.zero); continue; }

                if (!figure.IS_ATTACKING) seat.restingFoot = RestingFoot(figure, seat.shadow);
                Vector3 onBoard = transform.InverseTransformPoint(figure.transform.TransformPoint(seat.restingFoot));
                Vector3 displacement = onBoard - seat.fullRankFoot;
                displacement.z = 0; // the top face lies in MainBoard's local XY plane
                Offset(seat, seat.mesh.transform.parent.InverseTransformVector(transform.TransformVector(displacement)));
            }
        }

        private static Vector3 RestingFoot(Display_Figure figure, RectTransform shadow) =>
            figure.transform.InverseTransformPoint(shadow.TransformPoint(shadow.rect.center));

        private static void Offset(Seat seat, Vector3 next)
        {
            // Apply just the formation delta. The transform the artist placed remains the origin.
            if (next.Equals(seat.appliedOffset)) return;
            seat.mesh.transform.localPosition += next - seat.appliedOffset;
            seat.appliedOffset = next;
        }

        private void OnDisable()
        {
            Restore(nearSeats);
            Restore(farSeats);
        }

        private static void Restore(Seat[] seats)
        {
            if (seats == null) return;
            foreach (var seat in seats)
            {
                if (seat == null || !seat.mesh) continue;
                seat.mesh.forceRenderingOff = false;
                Offset(seat, Vector3.zero);
            }
        }
    }
}
