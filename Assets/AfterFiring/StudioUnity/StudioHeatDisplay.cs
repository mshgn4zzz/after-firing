using UnityEngine;
using UnityEngine.Rendering;

namespace AfterFiring.StudioUnity
{
    [DisallowMultipleComponent]
    public class StudioHeatDisplay : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField] private ParticleSystem _flecks;
        [SerializeField] private Volume _firingGrade;

        private bool _isHeating;

        public void SetUp(SpriteRenderer glow, ParticleSystem flecks, Volume firingGrade)
        {
            _glow = glow;
            _flecks = flecks;
            _firingGrade = firingGrade;
        }

        public void SetPaused(bool isPaused)
        {
            if (_isHeating == false)
            {
                return;
            }

            if (isPaused)
            {
                _flecks.Pause();
            }
            else
            {
                _flecks.Play();
            }
        }

        public void SetHeat(bool isHeating, float temperature)
        {
            if (_isHeating != isHeating)
            {
                _isHeating = isHeating;
                _glow.enabled = isHeating;
                _firingGrade.enabled = isHeating;

                if (isHeating)
                {
                    _flecks.Play();
                }
                else
                {
                    _flecks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (isHeating == false)
            {
                return;
            }

            float warmth = Mathf.Sin(temperature * Mathf.PI);
            _firingGrade.weight = warmth;
            _glow.color = new Color(1f, 0.57f, 0.29f, warmth * 0.26f);
        }
    }
}
