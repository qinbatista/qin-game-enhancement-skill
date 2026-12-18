using UnityEngine;

namespace QinCanvasKit
{
    // Unity's CPU ParticleSystem owns simulation. Its live particles are batched into
    // the existing UI mesh, preserving stencil clipping, depth and input behaviour.
    internal sealed class QinStageParticleBurst
    {
        private const int CAPACITY = 48;
        private readonly ParticleSystem system;
        private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[CAPACITY];
        private int alive;
        public bool Alive => alive > 0;
        private bool reported;

        public QinStageParticleBurst(Transform _parent)
        {
            GameObject node = new GameObject("Particle · feedback");
            node.transform.SetParent(_parent,false);
            system = node.AddComponent<ParticleSystem>();
            ParticleSystemRenderer renderer = node.GetComponent<ParticleSystemRenderer>();
            if (renderer)
            {
                renderer.enabled = false;
                renderer.sharedMaterial = QinStageMaterials.Particles;
            }
            system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            system.useAutoRandomSeed = false;
            system.randomSeed = 1107;
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = CAPACITY;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
        }

        public void Emit(QinStageFeedback.Cue _cue, Vector2 _at, Color _tint)
        {
            bool award = _cue == QinStageFeedback.Cue.Prize;
            int count = award ? 18 : _cue == QinStageFeedback.Cue.Stop ? 5 : 8;
            for (int i=0; i<count; i++)
            {
                float angle = i*2.399963f;
                float speed = (award ? 173 : 78) + i%4*13;
                ParticleSystem.EmitParams item = new ParticleSystem.EmitParams
                {
                    position = _at,
                    velocity = new Vector3(Mathf.Cos(angle)*speed,Mathf.Sin(angle)*speed-53,0),
                    startColor = _tint,
                    startSize = (i%3==0 ? 16 : 9)*(award ? 1.65f : 1),
                    startLifetime = (award ? .68f : .34f) + i%4*.06f
                };
                system.Emit(item,1);
            }
        }

        public void Step(float _seconds, bool _playing)
        {
            if (!_playing)
            {
                system.Clear(false);
                alive = 0;
                return;
            }
            if (system.particleCount==0) { alive = 0; return; }
            system.Simulate(Mathf.Min(.1f,_seconds),false,false,false);
            alive = system.GetParticles(particles);
            if (alive > 0 && !reported)
            {
                reported = true;
                Debug.Log($"[QinStageFx] particles={alive} capacity={CAPACITY}");
            }
        }

        public void Draw(QinStageLayer _layer)
        {
            for (int i=0; i<alive; ++i)
            {
                ParticleSystem.Particle p = particles[i];
                float fade = Mathf.Clamp01(p.remainingLifetime/p.startLifetime);
                _layer.Emit(QinStageLayer.Shape.Snow,p.position,p.startSize*(.48f+fade),p.startColor,fade);
            }
        }
    }
}
