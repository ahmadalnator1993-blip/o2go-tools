using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The move props' pictures (Core/EndlessDirector.Moves.cs), built from simple shapes to the rules' numbers: a house wall
    /// beside an outer lane with footprints at the wall-run height, a trampoline mattress on a bus roof, a wire from a bus
    /// roof down to a post on the pavement (HaraGame lays its cable to the prop's own heights and length), and a handrail at
    /// RailY along the lane's edge. Each comes in its own root; HaraGame pools them by kind.
    public sealed partial class HaraPalette
    {
        public GameObject MoveView(MoveKind k)
        {
            var root = new GameObject("Move_" + k); var r = root.transform;
            if (_root == null) _root = new GameObject("Hazards").transform;
            r.SetParent(_root, false);
            switch (k)
            {
                case MoveKind.Wall: MoveWall(r); break;
                case MoveKind.Trampoline: Trampoline(r); break;
                case MoveKind.Wire: Wire(r); break;
                case MoveKind.Rail: Rail(r); break;
            }
            return root;
        }

        /// A house wall MovesRules long, its face 1.05 m to the right of the lane centre (HaraGame mirrors it for the left):
        /// limestone with a painted band, dark footprints at the wall-run height and a chevron on the street pointing at it.
        void MoveWall(Transform r)
        {
            float L = MovesRules.WallBefore + MovesRules.WallAfter, H = 3.4f, x = 1.05f + .18f;
            var wall = new GameObject("wall").transform; wall.SetParent(r, false);
            Prim(PrimitiveType.Cube, wall, new Vector3(x, H / 2, L / 2), new Vector3(.36f, H, L), Or(Limestone, Wall));
            Coat(Prim(PrimitiveType.Cube, wall, new Vector3(x - .19f, 1.05f, L / 2), new Vector3(.02f, .5f, L - .4f), Paint), new Color(.15f, .55f, .62f));   // a painted band
            Coat(Prim(PrimitiveType.Cube, wall, new Vector3(x - .19f, .1f, L / 2), new Vector3(.02f, .2f, L), Paint), new Color(.35f, .3f, .28f));            // the plinth
            Prim(PrimitiveType.Cube, wall, new Vector3(x - .02f, H + .08f, L / 2), new Vector3(.5f, .16f, L + .2f), Or(Wall, Limestone));                       // the coping
            for (int i = 0; i < 7; i++)
            {   // footprints where he runs along it, slanting up from the start
                float z = 1.2f + i * 1.9f, y = Mathf.Min(RunRules.WallY + .25f, .45f + i * .35f);
                Coat(Prim(PrimitiveType.Cube, wall, new Vector3(x - .19f, y + (i % 2) * .16f, z), new Vector3(.015f, .1f, .26f), Paint), new Color(.12f, .09f, .1f));
            }
            for (int s = 0; s < 3; s++)   // chevrons on the street at the wall's start, pointing into it
            {
                Prim(PrimitiveType.Cube, r, new Vector3(.28f + s * .22f, .04f, .2f), new Vector3(.38f, .04f, .1f), Pickup, new Vector3(0, -50, 0));
                Prim(PrimitiveType.Cube, r, new Vector3(.28f + s * .22f, .04f, -.1f), new Vector3(.38f, .04f, .1f), Pickup, new Vector3(0, 50, 0));
            }
        }

        /// The trampoline mattress on the bus roof: a blue mat on a red frame with springs round it and up arrows on it.
        void Trampoline(Transform r)
        {
            Coat(Prim(PrimitiveType.Cube, r, new Vector3(0, .14f, .8f), new Vector3(1.5f, .08f, 1.6f), Paint), new Color(.85f, .2f, .22f));     // frame
            Coat(Prim(PrimitiveType.Cube, r, new Vector3(0, .2f, .8f), new Vector3(1.25f, .05f, 1.35f), Paint), new Color(.15f, .45f, .95f));    // the mat
            for (int x = -1; x <= 1; x += 2)
                for (int z = 0; z <= 1; z++)
                    Prim(PrimitiveType.Cylinder, r, new Vector3(x * .68f, .07f, .15f + z * 1.3f), new Vector3(.09f, .07f, .09f), Or(Glass, Wall));   // legs
            for (int i = 0; i < 10; i++)
            {   // springs round the rim
                float a = i / 10f * Mathf.PI * 2;
                Prim(PrimitiveType.Cylinder, r, new Vector3(Mathf.Cos(a) * .66f, .18f, .8f + Mathf.Sin(a) * .72f), new Vector3(.05f, .04f, .05f), Or(Glass, Wall));
            }
            for (int k = 0; k < 3; k++)
            {
                Prim(PrimitiveType.Cube, r, new Vector3(-.15f, .235f, .35f + k * .42f), new Vector3(.4f, .02f, .09f), Pickup, new Vector3(0, -40, 0));
                Prim(PrimitiveType.Cube, r, new Vector3(.15f, .235f, .35f + k * .42f), new Vector3(.4f, .02f, .09f), Pickup, new Vector3(0, 40, 0));
            }
        }

        /// The wire's pieces: a mast on the bus roof, the cable, a post on the pavement with an arm over the lane, the handle
        /// he holds. HaraGame places the mast, cable and post to the prop (WireLay).
        void Wire(Transform r)
        {
            var mast = new GameObject("mast").transform; mast.SetParent(r, false);
            Prim(PrimitiveType.Cylinder, mast, new Vector3(.95f, .9f, 0), new Vector3(.08f, .9f, .08f), Or(Wall, Limestone));
            Prim(PrimitiveType.Cube, mast, new Vector3(.48f, 1.78f, 0), new Vector3(1f, .06f, .06f), Or(Wall, Limestone));
            var post = new GameObject("post").transform; post.SetParent(r, false);
            Prim(PrimitiveType.Cylinder, post, new Vector3(1.05f, .5f, 0), new Vector3(.1f, .5f, .1f), Or(Wall, Limestone));   // scaled to the height by WireLay
            var arm = new GameObject("arm").transform; arm.SetParent(r, false);
            Prim(PrimitiveType.Cube, arm, new Vector3(.53f, 0, 0), new Vector3(1.1f, .07f, .07f), Or(Wall, Limestone));
            var cable = new GameObject("cable").transform; cable.SetParent(r, false);
            Coat(Prim(PrimitiveType.Cylinder, cable, Vector3.zero, new Vector3(.035f, 1f, .035f), Paint), new Color(.2f, .2f, .22f));
            var handle = new GameObject("handle").transform; handle.SetParent(r, false);
            Coat(Prim(PrimitiveType.Cube, handle, new Vector3(0, .1f, 0), new Vector3(.12f, .16f, .2f), Paint), new Color(.95f, .65f, .1f));   // the pulley
            Coat(Prim(PrimitiveType.Cylinder, handle, new Vector3(0, -.06f, 0), new Vector3(.03f, .14f, .03f), Paint), new Color(.3f, .3f, .3f));
            Coat(Prim(PrimitiveType.Cylinder, handle, new Vector3(0, -.2f, 0), new Vector3(.04f, .2f, .04f), Paint), new Color(.95f, .65f, .1f), new Vector3(0, 0, 90));   // the bar his hands close on
            for (int k = 0; k < 2; k++)   // chevrons on the roof: run to the end and grab it
                Prim(PrimitiveType.Cube, r, new Vector3(k == 0 ? -.22f : .22f, .04f, -1.4f), new Vector3(.55f, .04f, .12f), Pickup, new Vector3(0, k == 0 ? -35 : 35, 0));
        }

        /// A street handrail at RailY, its pipe 0.62 m right of the lane centre (HaraGame mirrors it), on posts every 2 m.
        void Rail(Transform r)
        {
            float L = MovesRules.RailLength, y = MovesRules.RailY, x = .62f;
            var rail = new GameObject("rail").transform; rail.SetParent(r, false);
            Coat(Prim(PrimitiveType.Cylinder, rail, new Vector3(x, y, L / 2), new Vector3(.07f, L / 2, .07f), Paint, new Vector3(90, 0, 0)), new Color(.78f, .8f, .84f));
            for (float z = 0; z <= L + .01f; z += 2f)
                Coat(Prim(PrimitiveType.Cylinder, rail, new Vector3(x, y / 2, z), new Vector3(.05f, y / 2, .05f), Paint), new Color(.45f, .47f, .5f));
            Coat(Prim(PrimitiveType.Cube, rail, new Vector3(x, .02f, -.3f), new Vector3(.4f, .04f, .4f), Paint), new Color(.95f, .75f, .1f));   // a yellow mark at its start
        }

        void Coat(GameObject g, Color c, Vector3 euler) { Coat(g, c); g.transform.localEulerAngles = euler; }
    }
}
