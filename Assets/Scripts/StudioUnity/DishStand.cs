using System;
using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterFiring.StudioUnity
{
    public class DishStand : IDisposable
    {
        private readonly Transform _stand;
        private readonly PlateMesh _plate;
        private readonly PlateMesh _peg;
        private readonly Material _brass;
        private readonly MountedDish _first;
        private readonly MountedDish _second;
        private readonly IDishArtwork _art;

        private float _deck;
        private float _elevation;
        private float _sway;
        private bool _isPair;

        public DishStand(Transform wheel, Texture grain, IDishArtwork art)
        {
            Shader shader = Resources.Load<Shader>("Shaders/Tableware/Porcelain");

            if (shader == null || shader.isSupported == false)
            {
                throw new InvalidOperationException("The workshop porcelain material is missing or unsupported.");
            }

            _art = art;
            _stand = new GameObject("Plate stand").transform;
            _stand.SetParent(wheel, false);
            _plate = PlateMesh.CreatePlate();
            _peg = PlateMesh.CreateRest();
            _brass = new Material(shader);
            _brass.SetTexture("_Microstructure", grain);
            _first = new MountedDish(_stand, _plate.Mesh, _peg.Mesh, _brass, _brass);
            _second = new MountedDish(_stand, _plate.Mesh, _peg.Mesh, _brass, _brass);
            _brass.SetFloat("_Metal", 1f);
        }

        public void Dispose()
        {
            _first.Dispose();
            _second.Dispose();
            _plate.Dispose();
            _peg.Dispose();
            Object.Destroy(_brass);

            if (_stand != null)
            {
                Object.Destroy(_stand.gameObject);
            }
        }

        public void Hide()
        {
            _stand.gameObject.SetActive(false);
        }

        public void Show(TableSession table, float deck)
        {
            _stand.gameObject.SetActive(true);
            _deck = deck;
            DishPiece piece = table.Piece;
            _isPair = DishPlacement.IsPair(piece.Technique, piece.IsComplete, table.Task.Count);
            _sway = 0f;
            _elevation = 1.013f;

            if (_isPair)
            {
                float spacing = DishPlacement.PairOffset;
                float scale = DishPlacement.PairScale;

                if (piece.Technique == DishTechnique.Twins)
                {
                    spacing = DishPlacement.GetSpacing(piece.Depth);
                    scale = 0.404f;
                }

                _elevation = scale * 1.013f;
                _first.Place(table.GetPiece(0), _art.Design, Vector3.left * spacing, scale, false);
                _second.Place(table.GetPiece(1), _art.Design, Vector3.right * spacing, scale, false);
                return;
            }

            bool isStack = piece.Technique == DishTechnique.Align || piece.Technique == DishTechnique.Lift;
            DishPiece basePiece = piece;

            if (isStack)
            {
                basePiece = table.GetPiece(1);
                Vector3 centre = new Vector3(piece.Tilt, -piece.Depth, -0.223f);
                float scale = DishPiece.SaucerScale;

                if (piece.Technique == DishTechnique.Lift)
                {
                    scale = piece.GetLiftScale();
                }

                _second.Place(table.GetPiece(0), _art.Design, centre, scale, true);
            }
            else
            {
                if (piece.Technique == DishTechnique.Stamp && table.Step > 0)
                {
                    basePiece = table.GetPiece(table.Step - 1);
                }

                _second.Hide();
            }

            if (basePiece.Technique == DishTechnique.Shape)
            {
                _elevation = 0.789f;
            }

            _first.Place(basePiece, _art.Design, Vector3.zero, 1f, false);
        }

        public void Frame(Camera camera, Rect viewport, Rect safeArea, Quaternion view)
        {
            float scale = Mathf.Min(safeArea.width / 720f, safeArea.height / 1280f);
            var placement = new DishPlacement(safeArea.size / scale, _isPair);
            float units = 2f * placement.Radius / (placement.Diameter * scale);
            _stand.localScale = Vector3.one * placement.Radius;
            _stand.localPosition = Vector3.up * (_deck + _elevation * placement.Radius);
            _stand.localRotation = view;
            Vector2 offset = safeArea.center - viewport.center + Vector2.up * (placement.Offset * scale);
            Vector3 center = _stand.position - view * new Vector3(offset.x, offset.y, 0f) * units;
            float size = units * viewport.height * 0.5f;
            float distance = Mathf.Max(9f, size * 4f + 2f);
            camera.transform.SetPositionAndRotation(center - view * Vector3.forward * distance, view);
            camera.orthographicSize = size;
        }

        public void UpdatePose(bool isComplete, Quaternion view, float seconds)
        {
            _first.SetAngle(_art.Angle);

            if (isComplete)
            {
                _sway += seconds;
                float swing = Mathf.Sin(0.74f * _sway) * 13f;
                _stand.localRotation = view * Quaternion.Euler(0f, swing, 0f);
            }
        }
    }
}
