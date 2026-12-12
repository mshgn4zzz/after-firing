using System;
using AfterFiring.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterFiring.StudioUnity
{
    public class MountedDish : IDisposable
    {
        private readonly Transform _holder;
        private readonly Transform _base;
        private readonly MeshFilter _display;
        private readonly Mesh _plate;
        private readonly Material _glaze;

        private PlateMesh _vase;

        public MountedDish(Transform parent, Mesh plate, Mesh peg, Material rest, Material glaze)
        {
            _plate = plate;
            _glaze = new Material(glaze);
            _holder = new GameObject("Ceramic and rest").transform;
            _holder.SetParent(parent, false);
            _display = PlaceMesh(_holder, "Decorated ceramic", plate, _glaze);
            _base = new GameObject("Pair of rests").transform;
            _base.SetParent(_holder, false);
            MeshFilter left = PlaceMesh(_base, "Left rest", peg, rest);
            MeshFilter right = PlaceMesh(_base, "Right rest", peg, rest);
            left.transform.localPosition = new Vector3(-0.334f, -0.948f, -0.004f);
            right.transform.localPosition = new Vector3(0.334f, -0.948f, -0.004f);
        }

        public void Dispose()
        {
            _vase?.Dispose();
            Object.Destroy(_glaze);
        }

        public void Hide()
        {
            _holder.gameObject.SetActive(false);
        }

        public void SetAngle(float angle)
        {
            _display.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Place(DishPiece piece, Texture design, Vector3 position, float scale, bool isInset)
        {
            _holder.gameObject.SetActive(true);
            _holder.localPosition = position;
            _holder.localScale = Vector3.one * scale;
            _holder.localRotation = Quaternion.identity;
            bool isVase = piece.Technique == DishTechnique.Shape;
            _base.gameObject.SetActive(isInset == false && isVase == false);
            _glaze.SetTexture("_Design", design);
            _glaze.SetVector("_Chart", new Vector4(position.x, position.y, scale, 0f));

            if (isVase)
            {
                if (_vase == null)
                {
                    _vase = PlateMesh.CreateVase();
                }

                _vase.Shape(piece.GetValue(0), piece.GetValue(1));
                _display.sharedMesh = _vase.Mesh;
                _holder.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                _glaze.SetVector("_Chart", new Vector4(position.x, position.y, scale, 1f));
            }
            else
            {
                _display.sharedMesh = _plate;
            }
        }

        private static MeshFilter PlaceMesh(Transform parent, string title, Mesh mesh, Material material)
        {
            var part = new GameObject(title);
            part.transform.SetParent(parent, false);
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return filter;
        }
    }
}
