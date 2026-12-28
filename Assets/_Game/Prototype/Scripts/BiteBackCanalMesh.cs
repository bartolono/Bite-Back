namespace BiteBack.Prototype
{
    // Added to the district's existing combined mesh. The shared water material
    // animates its surface on the GPU; no reflection camera or update loop.
    public static class BiteBackCanalMesh
    {
        public const int WaterMaterial = 8, ConcreteMaterial = 9, RailMaterial = 10;
        public const float BridgeLaneWidth = 5.6f, ApproachLength = 2;

        public static void Draw(BiteBackCityMesh mesh, CityCanal canal)
        {
            Surface(mesh, canal, canal.Rect(CityCanal.Middle, CityCanal.Middle, 60, CityCanal.WaterWidth), -.9f, WaterMaterial);
            Solid(mesh, canal, canal.Deck, -.55f, .55f, ConcreteMaterial);
            Surface(mesh, canal, canal.Rect(canal.BridgeU, CityCanal.Middle,
                CityCanal.DeckWidth - 1, CityCanal.DeckLength), .012f, 1);
            Surface(mesh, canal, canal.Rect(canal.BridgeU, CityCanal.Middle, BridgeLaneWidth, CityCanal.DeckLength), .024f, 0);
            for (int side = 0; side < 2; side++)
            {
                float v = CityCanal.Middle + (side == 0 ? -1 : 1) * (CityCanal.DeckLength + ApproachLength) / 2;
                // Tapers meet the adjacent road tiles and deck exactly, without
                // overlapping coplanar rectangles or abrupt changes in width.
                Approach(mesh, canal, v, 5, CityCanal.DeckWidth - 1, .012f, 1, side == 1);
                Approach(mesh, canal, v, BiteBackCityMesh.MainLaneHalfWidth * 2, BridgeLaneWidth, .024f, 0, side == 1);
                // Short piers below the deck, visible above the waterline.
                Solid(mesh, canal, canal.Rect(canal.BridgeU, CityCanal.Middle + (side == 0 ? -4 : 4), 8, .8f), -1.6f, 1.05f, ConcreteMaterial);
            }
            for (float v = CityCanal.WaterMin + 1.25f; v < CityCanal.WaterMax; v += 2.5f)
                Surface(mesh, canal, canal.Rect(canal.BridgeU, v, .09f, 1.2f), .032f, 2);
            foreach (var wall in canal.Barriers)
            {
                Solid(mesh, canal, wall.Footprint, wall.Bottom, wall.Height, ConcreteMaterial);
                Surface(mesh, canal, wall.Footprint, wall.Bottom + wall.Height + .002f, RailMaterial);
            }
            // Yellow ends make the narrowed bridge entrance readable from above.
            for (int side = -1; side <= 1; side += 2) for (int end = -1; end <= 1; end += 2)
                Surface(mesh, canal, canal.Rect(canal.BridgeU + side * (CityCanal.DeckWidth - CityCanal.RailWidth) / 2,
                    CityCanal.Middle + end * (CityCanal.DeckLength / 2 - .6f), CityCanal.RailWidth, 1.2f), 1.104f, 2);
        }
        static void Approach(BiteBackCityMesh mesh, CityCanal canal, float v,
            float roadWidth, float deckWidth, float y, int material, bool reverse)
        {
            var p = canal.Point(canal.BridgeU, v);
            mesh.Taper(p.X - canal.Key.X * BiteBackCityLayout.ChunkSize,
                p.Z - canal.Key.Z * BiteBackCityLayout.ChunkSize,
                reverse ? deckWidth : roadWidth, reverse ? roadWidth : deckWidth,
                ApproachLength, y, material, !canal.AlongX);
        }
        static void Surface(BiteBackCityMesh mesh, CityCanal canal, BiteBackNavRect rect, float y, int material)
        {
            mesh.Rect(rect.X - canal.Key.X * BiteBackCityLayout.ChunkSize,
                rect.Z - canal.Key.Z * BiteBackCityLayout.ChunkSize, rect.Width, rect.Depth, y, material);
        }
        static void Solid(BiteBackCityMesh mesh, CityCanal canal, BiteBackNavRect rect, float bottom, float height, int material)
        {
            mesh.Box(rect.X - canal.Key.X * BiteBackCityLayout.ChunkSize,
                rect.Z - canal.Key.Z * BiteBackCityLayout.ChunkSize, rect.Width, rect.Depth, bottom, height, material);
        }
    }
}
