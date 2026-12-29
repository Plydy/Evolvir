using UnityEngine;

namespace Evolvir
{
    internal enum Cue { Confirm, Slime, Step, Strike, Dash, Hurt, Mutate, Board, Roar, Growl, Gurgle, Chitter, Snarl, StompA, StompB }

    internal sealed class ExpeditionSound : MonoBehaviour
    {
        const string Folder="Audio/";
        readonly AudioClip[] clips=new AudioClip[System.Enum.GetValues(typeof(Cue)).Length];
        AudioSource steps, voices, stomps, chase;
        ExpeditionAudioChannel ambientBus, chaseBus;
        float mix, nextStomp, nextVoice, nextStep;
        bool chasing, alternate, heavy;
        AudioSource effects;
        float travelled;
        bool dashing;

        AudioSource Channel(ExpeditionAudioChannel.Bus bus,float volume,string label=null)
        {
            var node=new GameObject(label??bus.ToString());
            node.transform.SetParent(transform,false);
            var source=node.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.volume=volume;
            node.AddComponent<ExpeditionAudioChannel>().Select(bus);
            return source;
        }

        void Awake()
        {
            effects=Channel(ExpeditionAudioChannel.Bus.Effects,.78f);
            steps=Channel(ExpeditionAudioChannel.Bus.Effects,.78f,"Footsteps");
            voices=Channel(ExpeditionAudioChannel.Bus.Effects,.78f,"Creature voices");
            stomps=Channel(ExpeditionAudioChannel.Bus.Effects,.78f,"Maw stomps");
            var zone=GetComponent<ExpeditionSession>().zone;
            var music=Channel(ExpeditionAudioChannel.Bus.Music,.34f);
            ambientBus=music.GetComponent<ExpeditionAudioChannel>();
            ambientBus.SetGain(0);
            music.clip=Resources.Load<AudioClip>(Folder+(zone==ExpeditionZone.WasteBasin?"Theme":zone.ToString()));
            if(zone==ExpeditionZone.WasteBasin)
            {
                chase=Channel(ExpeditionAudioChannel.Bus.Music,.38f,"Pursuit");
                chase.clip=Resources.Load<AudioClip>(Folder+"Chase");
                chase.loop=true;
                chaseBus=chase.GetComponent<ExpeditionAudioChannel>();
                chaseBus.SetGain(0);
            }
            music.loop=true;
            if(music.clip) music.Play();
            for(int i=0;i<clips.Length;i++)
                clips[i]=Resources.Load<AudioClip>(Folder+(Cue)i);
        }

        public void SetChase(bool active)
        {
            if(!chase || !chase.clip || chasing==active) return;
            chasing=active;
            if(!active)
            {
                stomps.Stop();
                voices.Stop();
                return;
            }
            chase.Play();
            voices.Stop();
            voices.pitch=1f;
            voices.PlayOneShot(clips[(int)Cue.Roar],.83f);
            nextVoice=Time.time+3f;
            nextStomp=Time.time+.2f;
        }

        float fade;
        void Update()
        {
            if(fade>=1 && mix==(chasing?1:0)) return;
            fade=Mathf.MoveTowards(fade,1,Time.unscaledDeltaTime*2);
            mix=Mathf.MoveTowards(mix,chasing?1:0,Time.unscaledDeltaTime*1.25f);
            ambientBus.SetGain(fade*Mathf.Sqrt(1-mix));
            if(!chase) return;
            chaseBus.SetGain(Mathf.Sqrt(mix));
            if(!chasing && mix==0 && chase.isPlaying) chase.Stop();
        }

        public void Stomp(float distance)
        {
            if(!chasing || Time.time<nextStomp || distance>=26) return;
            nextStomp=Time.time+.32f;
            heavy=!heavy;
            stomps.PlayOneShot(clips[(int)(heavy?Cue.StompA:Cue.StompB)],
                .68f*Mathf.InverseLerp(26,3,distance));
        }

        public bool Growl(EnemyBehavior kind,float distance)
        {
            if(distance>=18 || Time.time<nextVoice || voices.isPlaying) return false;
            var (cue,pitch)=kind switch
            {
                EnemyBehavior.Predator => (Cue.Snarl,1.08f),
                EnemyBehavior.Toxic => (Cue.Gurgle,1f),
                EnemyBehavior.Ranged => (Cue.Chitter,.85f),
                EnemyBehavior.Armored => (Cue.Growl,.75f),
                EnemyBehavior.Miniboss => (Cue.Gurgle,.79f),
                EnemyBehavior.Boss => (Cue.Roar,1.17f),
                EnemyBehavior.Pursuer => (Cue.Growl,.8f),
                _ => (Cue.Chitter,1.13f)
            };
            nextVoice=Time.time+1.65f;
            voices.pitch=pitch;
            voices.PlayOneShot(clips[(int)cue],.62f*Mathf.InverseLerp(18,3,distance));
            return true;
        }

        public void Play(Cue cue)
        {
            var clip=clips[(int)cue];
            if(!clip || !effects || !effects.isActiveAndEnabled) return;
            float gain=cue switch
            {
                Cue.Confirm => .32f,
                Cue.Board => .55f,
                _ => .85f
            };
            effects.PlayOneShot(clip,gain);
        }

        public void Move(float speed,bool grounded,bool legs,bool sprint,bool dash)
        {
            if(dash && !dashing) Play(Cue.Dash);
            dashing=dash;
            if(!grounded || dash || speed<.1f) { travelled=0; return; }
            travelled+=speed*Time.deltaTime;
            float spacing=legs?(sprint?.97f:.74f):1.24f;
            if(travelled<spacing) return;
            travelled%=spacing;
            if(Time.time<nextStep) return;
            nextStep=Time.time+(sprint?.15f:.19f);
            alternate=!alternate;
            steps.pitch=alternate?.96f:1.04f;
            steps.PlayOneShot(clips[(int)(legs?Cue.Step:Cue.Slime)],sprint?.16f:.135f);
        }
    }
}
