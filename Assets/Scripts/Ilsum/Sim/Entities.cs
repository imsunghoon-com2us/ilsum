using System.Collections.Generic;
using UnityEngine;

namespace Ilsum
{
    /// <summary>위치를 가진 개체의 공통 베이스 (이펙트가 따라다닐 대상).</summary>
    public class Body
    {
        public float x, y;
        /// <summary>걷기 애니메이션용 누적 이동 거리 (렌더러가 프레임 선택에 사용)</summary>
        public float walk;
    }

    public sealed class Swing
    {
        public int step;
        public float t, dur, hitAt, ang, mul, kb, sgn;
        public bool hit;
    }

    public sealed class Player : Body
    {
        public float vx, vy, kx, ky, r = 12f, hp = 100f, maxHp = 100f, face = -Mathf.PI / 2f;
        public int combo;
        public Swing swing;                       // null 이면 휘두르는 중이 아님
        public readonly Swing swingBuf = new Swing();
        public float window, buffer, atkLock, dashT, dashCd, dDx, dDy = -1f, inv, afterT, flip = 1f, hurtT;
    }

    public sealed class Enemy : Body
    {
        public EType type;
        public bool boss, dead, hitDone, ticked;
        /// <summary>이번 프레임에 걸어서 이동했는지 (렌더러가 걷기 애니메이션 재생 여부에 사용)</summary>
        public bool moving;
        public float kx, ky, kbR, r, hp, maxHp, spd, dmg;
        public EState state;
        public float st, cd, flash, spawnT, face, aim, wmax, actT, actDur, cs, sgn;
        public EKind kind, lastAtk;
    }

    public sealed class Bullet
    {
        public float x, y, vx, vy, r, dmg, life;
        public bool dead;
    }

    public sealed class Orb
    {
        public float x, y, vx, vy, age, xp;
        public int g;
        public bool got;
    }

    public sealed class Particle
    {
        public float x, y, vx, vy, life, max, drag, size;
        public int kind;                          // 0: 스파크(선), 1: 점
        public Color32 col;
    }

    public enum FxKind { Arc, Line, Ring, Burst }

    public sealed class Fx
    {
        public FxKind k;
        public Body owner;                        // null 이면 (x,y) 고정
        public float x, y, r0, r1, life, age, w, ang, span, R, sgn, L;
        public bool big;
        public Color32 col;
    }

    public sealed class FloatText
    {
        public float x, y, life, max, vy;
        public string txt;
        public Color32 col;
        public float size;
        public int slot = -1;                     // 렌더 계층(TextLayer)이 할당하는 슬롯 번호
    }

    public sealed class Afterimage
    {
        public float x, y, life, max;
    }

    public sealed class GameData
    {
        public int wave, kills, gold, lvl = 1, bossN;
        public float xp, xpNext = 40f;
        public readonly int[] up = new int[3];    // Upgrade 인덱스: atk, spd, hp
        public readonly List<EType> queue = new List<EType>();
        public float spawnT, restT = 1.1f;
        public WState wstate = WState.Rest;
    }

    /// <summary>단순 객체 풀. WebGL에서 GC 스파이크를 줄이기 위해 사용한다.</summary>
    public sealed class Pool<T> where T : class, new()
    {
        readonly Stack<T> _free = new Stack<T>();
        public T Get() { return _free.Count > 0 ? _free.Pop() : new T(); }
        public void Release(T o) { _free.Push(o); }
    }
}
