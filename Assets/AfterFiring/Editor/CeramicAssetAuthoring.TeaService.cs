using System;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEditor;
using UnityEngine;

namespace AfterFiring.Editor
{
    public static partial class CeramicAssetAuthoring
    {
        public static void GenerateTeaService()
        {
            EnsureFolder("Meshes");

            for (VesselForm form = VesselForm.Amphora; form <= VesselForm.Bottle; form++)
            {
                VesselProfile profile = VesselProfile.Create(form);

                if (profile == null)
                {
                    throw new InvalidOperationException($"Missing profile for {form}.");
                }

                var builder = new CeramicMeshBuilder();
                builder.AddVessel(profile.Outline, profile.FirstPaintable, profile.LastPaintable, profile.Height,
                    profile.Rim);
                builder.AddDetails(profile);
                string name = form.ToString();
                Mesh mesh = builder.Build(name);

                if (mesh.vertexCount < 100 || mesh.bounds.size.x > 3.35f || mesh.bounds.size.y > 2.22f)
                {
                    throw new InvalidOperationException($"{name} does not fit on the wheel.");
                }

                if (profile.IsDoubleHandle && Mathf.Abs(mesh.bounds.center.x) > .005f)
                {
                    throw new InvalidOperationException($"The two handles on {name} should be symmetrical.");
                }

                int vertexCount = mesh.vertexCount;
                SaveMesh(name, mesh);
                Debug.Log($"Created {name} with {vertexCount} vertices.");
            }

            AssetDatabase.SaveAssets();
        }
    }
}
