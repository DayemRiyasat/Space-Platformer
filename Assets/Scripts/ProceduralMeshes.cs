using UnityEngine;

// Small mesh generators, used at build time to make shapes Unity has no
// primitive for. Saved out as .asset meshes so nothing is generated at runtime.
public static class ProceduralMeshes
{
    // Ring that orbits the droid.
    public static Mesh Torus(float majorRadius, float minorRadius, int majorSegments, int minorSegments)
    {
        majorSegments = Mathf.Max(3, majorSegments);
        minorSegments = Mathf.Max(3, minorSegments);

        int vertexCount = (majorSegments + 1) * (minorSegments + 1);
        var vertices = new Vector3[vertexCount];
        var normals = new Vector3[vertexCount];
        var uvs = new Vector2[vertexCount];

        for (int i = 0; i <= majorSegments; i++)
        {
            float u = (float)i / majorSegments;
            float theta = u * Mathf.PI * 2f;
            Vector3 ringCentre = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta)) * majorRadius;
            Vector3 outward = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));

            for (int j = 0; j <= minorSegments; j++)
            {
                float v = (float)j / minorSegments;
                float phi = v * Mathf.PI * 2f;
                Vector3 normal = outward * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi);

                int index = i * (minorSegments + 1) + j;
                vertices[index] = ringCentre + normal * minorRadius;
                normals[index] = normal;
                uvs[index] = new Vector2(u, v);
            }
        }

        var triangles = new int[majorSegments * minorSegments * 6];
        int t = 0;
        for (int i = 0; i < majorSegments; i++)
        {
            for (int j = 0; j < minorSegments; j++)
            {
                int a = i * (minorSegments + 1) + j;
                int b = a + minorSegments + 1;

                triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
            }
        }

        var mesh = new Mesh { name = "Torus" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Faceted shard used for collectibles. Flat-shaded on purpose.
    public static Mesh Octahedron(float radius, float height)
    {
        Vector3[] corners =
        {
            new Vector3(0f,  height, 0f),
            new Vector3(0f, -height, 0f),
            new Vector3( radius, 0f, 0f),
            new Vector3(0f, 0f,  radius),
            new Vector3(-radius, 0f, 0f),
            new Vector3(0f, 0f, -radius)
        };

        int[] faces =
        {
            0,2,3, 0,3,4, 0,4,5, 0,5,2,
            1,3,2, 1,4,3, 1,5,4, 1,2,5
        };

        // Split every face so each gets its own normal, giving hard facets.
        var vertices = new Vector3[faces.Length];
        var normals = new Vector3[faces.Length];
        var triangles = new int[faces.Length];

        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = corners[faces[i]];
            Vector3 b = corners[faces[i + 1]];
            Vector3 c = corners[faces[i + 2]];
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;

            vertices[i] = a; vertices[i + 1] = b; vertices[i + 2] = c;
            normals[i] = normal; normals[i + 1] = normal; normals[i + 2] = normal;
            triangles[i] = i; triangles[i + 1] = i + 1; triangles[i + 2] = i + 2;
        }

        var mesh = new Mesh { name = "Shard" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // A curved shell segment cut from a unit sphere, centred on +Z. Used for the
    // droid's visor and brow so they wrap the head instead of sitting on it as
    // flat slabs. Generated at radius 1 and scaled per instance, which lets it
    // hug a non-spherical head exactly.
    // Latitudes are degrees from the equator; lonSpan is the total sweep.
    public static Mesh SphericalBand(float latMinDeg, float latMaxDeg, float lonSpanDeg,
                                     int lonSegments, int latSegments)
    {
        lonSegments = Mathf.Max(3, lonSegments);
        latSegments = Mathf.Max(1, latSegments);

        int columns = lonSegments + 1;
        int rows = latSegments + 1;
        int shellVertices = columns * rows;

        // Two shells: one facing out, one facing in, so the band reads correctly
        // from any angle without relying on a guess about winding order.
        var vertices = new Vector3[shellVertices * 2];
        var normals = new Vector3[shellVertices * 2];
        var uvs = new Vector2[shellVertices * 2];

        for (int row = 0; row < rows; row++)
        {
            float v = (float)row / latSegments;
            float lat = Mathf.Lerp(latMinDeg, latMaxDeg, v) * Mathf.Deg2Rad;

            for (int col = 0; col < columns; col++)
            {
                float u = (float)col / lonSegments;
                float lon = Mathf.Lerp(-lonSpanDeg * 0.5f, lonSpanDeg * 0.5f, u) * Mathf.Deg2Rad;

                Vector3 point = new Vector3(
                    Mathf.Cos(lat) * Mathf.Sin(lon),
                    Mathf.Sin(lat),
                    Mathf.Cos(lat) * Mathf.Cos(lon));

                int index = row * columns + col;
                vertices[index] = point;
                normals[index] = point;
                uvs[index] = new Vector2(u, v);

                vertices[index + shellVertices] = point;
                normals[index + shellVertices] = -point;
                uvs[index + shellVertices] = new Vector2(u, v);
            }
        }

        var triangles = new int[lonSegments * latSegments * 12];
        int t = 0;
        for (int row = 0; row < latSegments; row++)
        {
            for (int col = 0; col < lonSegments; col++)
            {
                int a = row * columns + col;
                int b = a + 1;
                int c = a + columns;
                int d = c + 1;

                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;

                int a2 = a + shellVertices, b2 = b + shellVertices;
                int c2 = c + shellVertices, d2 = d + shellVertices;

                triangles[t++] = a2; triangles[t++] = b2; triangles[t++] = c2;
                triangles[t++] = b2; triangles[t++] = d2; triangles[t++] = c2;
            }
        }

        var mesh = new Mesh { name = "Band" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Flat disc facing +Y, used for the landing shadow.
    public static Mesh Disc(int segments)
    {
        segments = Mathf.Max(3, segments);

        var vertices = new Vector3[segments + 1];
        var normals = new Vector3[segments + 1];
        var uvs = new Vector2[segments + 1];

        vertices[0] = Vector3.zero;
        normals[0] = Vector3.up;
        uvs[0] = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < segments; i++)
        {
            float a = (float)i / segments * Mathf.PI * 2f;
            float x = Mathf.Cos(a), z = Mathf.Sin(a);
            vertices[i + 1] = new Vector3(x, 0f, z) * 0.5f;
            normals[i + 1] = Vector3.up;
            uvs[i + 1] = new Vector2(x * 0.5f + 0.5f, z * 0.5f + 0.5f);
        }

        var triangles = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = (i + 1) % segments + 1;
        }

        var mesh = new Mesh { name = "Disc" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}
