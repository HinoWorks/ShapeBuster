#ifndef BLOCK_ZOMBIE_INCLUDED
#define BLOCK_ZOMBIE_INCLUDED

// ゾンビの顔と腐敗。BlockLevelFill と BlockBossFill で共通。
// 使う側の CBUFFER に次の値を宣言してから include する。
// （_Cured は BLOCK_FACE_RECT を定義する BlockLevelFill だけが使う）
// _DotScale, _Zombie, _Seed, _EyeColor, _MouthColor, _TeethColor, _RotColor, _RotAmount, _WoundColor,
// _Regen, _PodColor, _PodDim, _VeinAmount, _RegenGlow, _RegenCharge, _HealPulse, _ArmorSide, _Bloat, _BoilColor, _Split, _StitchColor, _PatchTint, _SplitSide, _Ghost, _PodCrack, _Flinch, _Adult

struct ZombieMask
{
    float rot;
    float wound;
    float eye;
    float shadow;
    float mouth;
    float teeth;
    float pod;
    float podLight;
    float podDark;
    float vein;
    float brow;
    float boil;
    float boilShade;
    float sheen;
    float seam;
    float stitch;
    float halfShade;
    float sweat;
};

// 顔の動き（秒）。まばたきと、口のもぐもぐ。
#define ZOMBIE_BLINK_MIN 2.5
#define ZOMBIE_BLINK_MAX 5.5
#define ZOMBIE_BLINK_CLOSED 0.13
#define ZOMBIE_CHEW_MIN 4.0
#define ZOMBIE_CHEW_MAX 8.0
#define ZOMBIE_CHEW_TIME 0.9
#define ZOMBIE_CHEW_RATE 2.2

float Box(float2 p, float x0, float y0, float w, float h)
{
    return step(x0, p.x) * step(p.x, x0 + w - 0.5) * step(y0, p.y) * step(p.y, y0 + h - 0.5);
}

/// 左右の殻がブロックの内側に入り込む列数。BlockPiece の殻の配置と合わせる。
float ShellInnerCols(float totalX)
{
    return max(2.0, floor(totalX * 0.3));
}

/// 段 14 の大人の顔。p は顔の左下からのドット位置（上が +y）、size は顔の一辺のドット数。
/// _Adult 1：閉じた笑い目（大きい顔は山なりの弧、小さい顔は横線）と、両端の上がった大きな口。目と口は _EyeColor・_MouthColor。
/// _Adult 2：ふつうの人の顔。点の目（まばたきする）と、小さな横一文字の口。
ZombieMask BuildAdult(float2 p, float size, float seed, float inFace)
{
    ZombieMask m = (ZombieMask)0;
    float eyeSize = max(1.0, floor(size / 7.0));
    float eyeRow = floor(size * 0.55);
    float inset = max(1.0, floor(size * 0.2));
    float mouthRow = max(1.0, floor(size * 0.22));
    float halfW = max(1.0, floor(size * 0.25));
    float cx = floor(size * 0.5);
    float eye = 0.0;
    float mouth = 0.0;
    float shadow = 0.0;

    if (_Adult < 1.5)
    {
        // 閉じた笑い目。
        if (size >= 9.0)
        {
            float arm = eyeSize;
            float w = arm * 2.0 + 1.0;
            float lx = inset;
            float rx = size - inset - w;
            for (int side = 0; side < 2; side++)
            {
                float x0 = side == 0 ? lx : rx;
                float k = p.x - x0;
                float inW = step(0.0, k) * step(k, w - 1.0);
                float rise = arm - abs(k - arm);          // まん中ほど高い
                eye += inW * step(abs(p.y - (eyeRow + floor(rise * 0.5 + 0.5))), 0.25 + floor(eyeSize * 0.5));
            }
        }
        else
        {
            float w = 2.0;
            eye = Box(p, inset, eyeRow, w, 1.0) + Box(p, size - inset - w, eyeRow, w, 1.0);
        }
        // 両端の上がった大きな口。
        float depth = max(1.0, floor(halfW * 0.6));
        float k = p.x - cx;
        float inW = step(-halfW - 0.25, k) * step(k, halfW + 0.25);
        float t = abs(k) / halfW;
        float row = mouthRow + floor(t * t * depth + 0.5);
        mouth = inW * step(abs(p.y - row), 0.25);
    }
    else
    {
        // 人の顔：左右そろった点の目。当たると少し見開く。
        float wide = step(0.001, _Flinch) * (size >= 6.0 ? 1.0 : 0.0);
        float es = eyeSize + wide;
        float leftCol = inset;
        float rightCol = size - inset - es;
        eye = Box(p, leftCol, eyeRow, es, es) + Box(p, rightCol, eyeRow, es, es);
        float period = lerp(ZOMBIE_BLINK_MIN, ZOMBIE_BLINK_MAX, Hash21(float2(seed * 13.3, 4.4)));
        float phase = frac(_Time.y / period + Hash21(float2(seed * 3.7, 9.1)));
        float blink = step(phase, ZOMBIE_BLINK_CLOSED / period) * step(_Flinch, 0.001);
        float lid = Box(p, leftCol, eyeRow + floor(es * 0.5), es, 1.0) + Box(p, rightCol, eyeRow + floor(es * 0.5), es, 1.0);
        shadow = saturate(lid) * blink;
        eye *= 1.0 - blink;
        // 小さな口。当たると少し開く。
        float mw = max(1.0, halfW);
        float mx = cx - floor(mw * 0.5);
        mouth = Box(p, mx, mouthRow, mw, 1.0) + step(0.001, _Flinch) * Box(p, mx, mouthRow - 1.0, mw, 1.0);
    }

    m.eye = saturate(eye) * inFace;
    m.mouth = saturate(mouth) * inFace * (1.0 - m.eye);
    m.shadow = shadow * inFace * (1.0 - m.eye);
    return m;
}

/// ドット番号 cell、ブロック全体のドット数 total、マス数 cells から顔と腐敗の位置を求める。
ZombieMask BuildZombieSeeded(float2 cell, float2 total, float2 cells, float seed)
{
    ZombieMask m = (ZombieMask)0;
#ifdef BLOCK_NO_ZOMBIE
    return m;
#endif
    if (_Zombie < 0.5) return m;

    float s0 = Hash21(float2(seed * 91.7, 3.1));
    float s1 = Hash21(float2(seed * 57.3, 8.9));
    float s2 = Hash21(float2(seed * 23.9, 1.7));
    float s3 = Hash21(float2(seed * 71.1, 5.3));

    // 腐敗：ノイズのまだらを暗く緑寄りにし、ところどころに傷のドットを置く。
    float n = ValueNoise(cell * 0.3 + seed * 37.0);
    m.rot = step(1.0 - saturate(_RotAmount), n);
    m.wound = m.rot * step(0.9, Hash21(cell + seed * 13.1));

    // 顔：短い辺のドット数を一辺とする正方形。縦長は上寄せ、それ以外は中央。
    float scale = max(_DotScale, 1.0);
    float size = max(3.0, round(min(cells.x, cells.y) * scale));
    float ox = floor((total.x - size) * 0.5);
    float oy = cells.y > cells.x + 0.5 ? floor(total.y - size) : floor((total.y - size) * 0.5);
#ifdef BLOCK_FACE_RECT
    // 三角や五角形では、形からはみ出さないように顔を縮めてずらす。
    if (_FaceRect.x > 0.01)
    {
        size = max(5.0, round(size * _FaceRect.x));
        float2 corner = floor(total * (0.5 + _FaceRect.yz) - size * 0.5 + 0.05);
        ox = corner.x;
        oy = corner.y;
    }
#endif
    float2 p = cell - float2(ox, oy);
    float inFace = Box(p, 0.0, 0.0, size, size);

    // 段 14 の大人（_Adult 1：ワクチン②の前の黒い笑い顔、2：②のあとの人の顔）。腐敗も傷も無い。
    if (_Adult > 0.5)
        return BuildAdult(p, size, seed, inFace);

    // ワクチンを撒いたあとの顔（_Cured）。ボスのシェーダーには無い。
    float cured = 0.0;
#ifdef BLOCK_FACE_RECT
    cured = _Cured;
#endif

    // 目：左右で高さや大きさをずらして虚ろにする。
    float eyeSize = max(1.0, floor(size / 7.0));
    float eyeRow = floor(size * 0.55);
#ifdef BLOCK_FACE_RECT
    // 小さい顔では、目と口が同じ段に重ならないように目を上げる。
    if (_FaceRect.x > 0.01)
        eyeRow = max(eyeRow, max(1.0, floor(size * 0.22)) + 2.0);
#endif
    float inset = max(1.0, floor(size * 0.2));
    float leftCol = inset;
    float rightCol = size - inset - eyeSize;
    if (_ArmorSide > 1.5)
    {
        // 左右の殻に目が隠れないよう、内側へ寄せる。
        float shellCols = ShellInnerCols(total.x);
        leftCol = max(leftCol, shellCols - ox);
        rightCol = min(rightCol, total.x - shellCols - ox - eyeSize);
    }
    float leftRow = eyeRow - (s0 < 0.35 ? 1.0 : 0.0);
    float rightRow = eyeRow - (s0 >= 0.35 && s0 < 0.7 ? 1.0 : 0.0);
    float big = size >= 8.0 && s1 > 0.55 ? 1.0 : 0.0;
    float leftSize = eyeSize + (s0 >= 0.35 ? big : 0.0);
    float rightSize = eyeSize + (s0 < 0.35 ? big : 0.0);
    rightCol -= rightSize - eyeSize;

    // 当たったときのびくっ（_Flinch が 0 より大きい間）：目を 1 ドット大きく見開く。
    // 撒いたあとは見開かない。
    float wide = step(0.001, _Flinch) * (size >= 6.0 ? 1.0 : 0.0) * step(cured, 0.5);
    leftSize += wide;
    rightSize += wide;
    rightCol -= wide;
    float eye = saturate(Box(p, leftCol, leftRow, leftSize, leftSize) + Box(p, rightCol, rightRow, rightSize, rightSize));
    float shadow = saturate(Box(p, leftCol, leftRow - 1.0, leftSize, 1.0) + Box(p, rightCol, rightRow - 1.0, rightSize, 1.0));

    // まばたき：ゾンビごとに間隔（ZOMBIE_BLINK_MIN〜MAX 秒）と始まりをずらし、ZOMBIE_BLINK_CLOSED 秒だけ目を閉じる。
    // 閉じた目は、目の真ん中の段を影の色の横線にする（1 ドットの目は、影の色の点になる）。
    float blink;
    {
        float period = lerp(ZOMBIE_BLINK_MIN, ZOMBIE_BLINK_MAX, Hash21(float2(seed * 13.3, 4.4)));
        float phase = frac(_Time.y / period + Hash21(float2(seed * 3.7, 9.1)));
        blink = step(phase, ZOMBIE_BLINK_CLOSED / period) * step(_Flinch, 0.001);
        float lid = saturate(Box(p, leftCol, leftRow + floor(leftSize * 0.5), leftSize, 1.0)
            + Box(p, rightCol, rightRow + floor(rightSize * 0.5), rightSize, 1.0));
        shadow = lerp(shadow, saturate(shadow + lid), blink);
        eye *= 1.0 - blink;
    }

    // 眉（BLOCK_ZOMBIE_BROW のときだけ）：目の上に、内側へ下がる怒り眉を置く。
    float brow = 0.0;
#ifdef BLOCK_ZOMBIE_BROW
    {
        float bw = leftSize + 1.0;
        float half1 = floor(bw * 0.5);
        float lTop = leftRow + leftSize + 1.0;
        brow += Box(p, leftCol - 1.0, lTop, half1, 1.0) + Box(p, leftCol - 1.0 + half1, lTop - 1.0, bw - half1, 1.0);
        bw = rightSize + 1.0;
        half1 = floor(bw * 0.5);
        float rTop = rightRow + rightSize + 1.0;
        brow += Box(p, rightCol, rTop - 1.0, bw - half1, 1.0) + Box(p, rightCol + bw - half1, rTop, half1, 1.0);
        brow = saturate(brow);
    }
#endif

    // 口：歯抜けの笑い、開いた穴、ゆがんだ線の三種類。
    float mouthRow = max(1.0, floor(size * 0.22));
    float halfW = max(1.0, floor(size * 0.25));
    float shift = size >= 8.0 ? (s2 < 0.33 ? -1.0 : (s2 > 0.66 ? 1.0 : 0.0)) : 0.0;
    float mx = floor(size * 0.5) - halfW + shift;
    float mw = halfW * 2.0;
    float mouthType = floor(s3 * 3.0);

    float mouth = 0.0;
    float teeth = 0.0;
    float mouthBottom = mouthRow;   // 口のいちばん下の段。もぐもぐで、この 1 段下を開ける。
    if (mouthType < 0.5)
    {
        float row1 = Box(p, mx, mouthRow, mw, 1.0);
        float missing = floor(Hash21(float2(seed * 5.7, 2.2)) * mw);
        float k = p.x - mx;
        float isTooth = step(frac(k * 0.5), 0.25) * (1.0 - step(abs(k - missing), 0.25));
        teeth = row1 * isTooth;
        mouth = row1 * (1.0 - isTooth);
    }
    else if (mouthType < 1.5)
    {
        float h = mouthRow >= 2.0 ? 2.0 : 1.0;
        mouth = Box(p, mx, mouthRow - h + 1.0, mw, h);
        mouthBottom = mouthRow - h + 1.0;
        float fangX = s2 < 0.5 ? mx : mx + mw - 1.0;
        teeth = size >= 8.0 ? mouth * Box(p, fangX, mouthRow, 1.0, 1.0) : 0.0;
        mouth *= 1.0 - teeth;
    }
    else
    {
        float endX = s2 < 0.5 ? mx - 1.0 : mx + mw;
        mouth = saturate(Box(p, mx, mouthRow, mw, 1.0) + Box(p, endX, mouthRow + 1.0, 1.0, 1.0));
    }

    // 口のもぐもぐ：ゾンビごとに間隔（ZOMBIE_CHEW_MIN〜MAX 秒）をずらし、そのはじめの ZOMBIE_CHEW_TIME 秒だけ、
    // ZOMBIE_CHEW_RATE 回／秒で口の下に 1 段開ける。顔の下の端まで口があるときは動かさない。
    {
        float period = lerp(ZOMBIE_CHEW_MIN, ZOMBIE_CHEW_MAX, Hash21(float2(seed * 17.9, 6.6)));
        float since = frac(_Time.y / period + Hash21(float2(seed * 5.1, 2.8))) * period;
        float open = step(since, ZOMBIE_CHEW_TIME) * step(0.5, frac(since * ZOMBIE_CHEW_RATE));
        open = max(open, step(0.001, _Flinch));   // びくっの間は、口を開けたままにする
        float jaw = step(1.0, mouthBottom) * Box(p, mx, mouthBottom - 1.0, mw, 1.0);
        mouth = saturate(mouth + jaw * open);
    }

    // ワクチンを撒いたあと：顔の形は元のまま、傷と目の下のくまを消し、腐敗を薄くして、口の両端を 1 ドットずつ上げる。
    if (cured > 0.5)
    {
        m.wound = 0.0;
        m.rot *= 0.4;
        shadow *= blink;
        if (mouthRow + 1.0 < eyeRow)
            mouth = saturate(mouth + Box(p, mx - 1.0, mouthRow + 1.0, 1.0, 1.0) + Box(p, mx + mw, mouthRow + 1.0, 1.0, 1.0));
    }

    // 再生の種：額に埋まった、角を落とした 4×4 以上の塊。
    // 左上に光のドット、右下に影の縁を付けて宝石のように見せ、真下を 1 ドット暗くする。
    float pod = 0.0;
    float podLight = 0.0;
    float podDark = 0.0;
    float podRim = 0.0;
    if (_Regen > 0.5)
    {
        float pw = max(4.0, round(size * 0.4));
        float ph = pw;
        float px0 = floor((size - pw) * 0.5);
        // 上の輪郭に隠れないよう、上端から 1 ドット空ける。
        float py0 = max(0.0, min(eyeRow + 1.0, size - 2.0 - ph));
#ifdef BLOCK_ZOMBIE_BROW
        // ボスの種は菱形の結晶。奇数の幅にして先を 1 ドットにそろえ、右下の辺を暗く、左上に光を置く。
        pw = pw - (1.0 - fmod(pw, 2.0));
        ph = pw;
        float hw = (pw - 1.0) * 0.5;
        float2 q = p - float2(px0 + hw, py0 + hw);
        float dd = abs(q.x) + abs(q.y);
        pod = step(dd, hw + 0.25);
        podLight = step(abs(q.x + hw * 0.4), 0.6) * step(abs(q.y - hw * 0.4), 0.6);
        podDark = pod * step(hw - 1.25, dd) * step(0.0, q.x - q.y);
        podRim = step(abs(q.x), hw - 1.0) * step(abs(q.y + hw + 1.0), 0.25);
#else
        pod = Box(p, px0, py0, pw, ph);
        float corners = Box(p, px0, py0, 1.0, 1.0) + Box(p, px0 + pw - 1.0, py0, 1.0, 1.0)
            + Box(p, px0, py0 + ph - 1.0, 1.0, 1.0) + Box(p, px0 + pw - 1.0, py0 + ph - 1.0, 1.0, 1.0);
        pod *= 1.0 - saturate(corners);
        podLight = Box(p, px0 + 1.0, py0 + ph - 2.0, 1.0, 1.0);
        podDark = saturate(Box(p, px0 + 1.0, py0, pw - 1.0, 1.0) + Box(p, px0 + pw - 1.0, py0 + 1.0, 1.0, ph - 2.0));
        podRim = Box(p, px0 + 1.0, py0 - 1.0, pw - 2.0, 1.0);
#endif
        // 再生ボスの種のひび。ダメージを受けるほど暗いドットが増える。
        float crack = step(1.0 - saturate(_PodCrack) * 0.65, Hash21(floor(p) * 1.37 + seed * 3.1));
        podDark = saturate(podDark + crack);

        // 血管：種から伸びる 1 ドット幅の筋。回復が溜まるほど遠くまで伸びる。
        float2 podCenter = float2(px0 + pw * 0.5, py0 + ph * 0.5);
        float dist = length(p + 0.5 - podCenter) / size;
        float reach = lerp(0.3, 0.85, saturate(_RegenCharge));
        float vn = ValueNoise(cell * 0.5 + seed * 11.0);
        m.vein = step(abs(vn - 0.5), _VeinAmount) * step(dist, reach) * (1.0 - pod);
    }

    m.pod = pod * inFace;
    m.podLight = podLight * m.pod;
    m.podDark = podDark * m.pod;
    m.eye = eye * inFace * (1.0 - m.pod);
    m.shadow = saturate(shadow + podRim) * inFace * (1.0 - m.eye) * (1.0 - m.pod);
    m.brow = brow * inFace * (1.0 - m.eye);
    m.mouth = mouth * inFace;
    m.teeth = teeth * inFace;
    // 膨張：膿の粒を散らし、左上に丸みの光沢を置く。粒は顔の部品の上には出さない。
    if (_Bloat > 0.5)
    {
        float parts = saturate(m.eye + m.shadow + m.mouth + m.teeth + m.brow);
        float boil = step(0.93, Hash21(cell + seed * 7.3)) * (1.0 - parts);
        float above = step(0.93, Hash21(cell + float2(0.0, 1.0) + seed * 7.3));
        m.boil = boil;
        m.boilShade = (1.0 - boil) * above * (1.0 - parts);
        float2 q = (cell + 0.5) / max(total, 1.0);
        m.sheen = step(length(q - float2(0.3, 0.74)), 0.1) * (1.0 - parts) * (1.0 - boil);
        m.rot *= 0.5;
    }

    // 分裂：別の死体を縫い合わせた継ぎはぎ。
    // 親（_SplitSide 0）は真ん中を縦に縫い、右半分を別の肌の色にする。
    // 子（_SplitSide -1 が左、1 が右）は、切られた側の縁に縫い目が残り、右の子は全身が別の肌の色。
    if (_Split > 0.5)
    {
        float inside = step(1.0, cell.y) * step(cell.y, total.y - 2.0);
        // 縫い糸は 2 ドットおき。縫い目をまたぐ横向きの糸にする。
        float stitchRow = step(abs(fmod(cell.y + floor(total.y * 0.5), 3.0) - 1.0), 0.25);
        float dx;
        if (abs(_SplitSide) < 0.5)
        {
            float col = floor(total.x * 0.5);
            dx = cell.x - col;
            m.halfShade = step(col + 0.5, cell.x);
            m.stitch = step(abs(dx), 1.25) * stitchRow * inside;
        }
        else
        {
            // 子の縫い目は、輪郭のすぐ内側の列。糸は内側へ 1 ドットだけ伸びる。
            float col = _SplitSide < 0.0 ? total.x - 2.0 : 1.0;
            dx = cell.x - col;
            m.halfShade = step(0.0, _SplitSide);
            float toward = _SplitSide < 0.0 ? -dx : dx;
            m.stitch = step(abs(dx), 0.25) * stitchRow * inside
                + step(abs(toward - 1.0), 0.25) * stitchRow * inside;
        }
        m.seam = step(abs(dx), 0.25) * inside * (1.0 - m.stitch);
        m.rot *= 0.5;
    }

    // 幽霊：腐敗と傷はほとんど出さない。
    if (_Ghost > 0.5)
        m.rot *= 0.3;

#ifdef BLOCK_FACE_RECT
    // せっかち：右のこめかみに、2 ドットの汗を 1 つ。
    if (_Sweat > 0.5)
    {
        m.sweat = Box(p, size - 1.0, eyeRow + 1.0, 1.0, 2.0) * (1.0 - m.eye);
        m.wound *= 1.0 - m.sweat;
    }
#endif

    // 顔の部品の上には傷を出さない。
    float face = saturate(m.eye + m.shadow + m.mouth + m.teeth + m.pod + m.vein + m.brow);
    m.wound *= 1.0 - face;

    return m;
}

/// 個体の種 _Seed で顔を描く。
ZombieMask BuildZombie(float2 cell, float2 total, float2 cells)
{
    return BuildZombieSeeded(cell, total, cells, _Seed);
}

half3 ZombieColor(half3 color, ZombieMask m)
{
    // 膨張は肌を黄ばませる。
    color = lerp(color, color * half3(1.12, 1.08, 0.62), saturate(_Bloat) * 0.6);
    // 幽霊は肌を青白くする。HP の色の段が読めるよう、元の色も少し残す。
    half grey = dot(color, half3(0.3, 0.55, 0.15));
    color = lerp(color, grey * half3(0.8, 1.0, 1.15) + half3(0.18, 0.24, 0.3), saturate(_Ghost) * 0.6);
    color = lerp(color, color * _PatchTint.rgb, m.halfShade);
    color = lerp(color, color * _RotColor.rgb, m.rot);
    color = lerp(color, color * 0.25, m.seam);
    color = lerp(color, _StitchColor.rgb, m.stitch);
    color = lerp(color, color * 1.25 + 0.06, m.sheen);
    color = lerp(color, color * 0.6, m.boilShade);
    color = lerp(color, _BoilColor.rgb, m.boil);
    color = lerp(color, _WoundColor.rgb, m.wound);
    half3 veinColor = lerp(_PodDim.rgb, _PodColor.rgb, saturate(_RegenGlow) * 0.6);
    veinColor = lerp(veinColor, half3(1.0, 1.0, 1.0), saturate(_HealPulse) * 0.5);
    color = lerp(color, veinColor, m.vein * 0.85);
    color = lerp(color, color * 0.55, m.shadow);
    color = lerp(color, _MouthColor.rgb, saturate(m.mouth + m.brow));
    color = lerp(color, _TeethColor.rgb, m.teeth);
    // 継ぎはぎの側の目は、白く濁った別人の目。
    half3 eyeColor = lerp(_EyeColor.rgb, half3(0.92, 0.93, 0.88), m.halfShade * saturate(_Split));
    color = lerp(color, eyeColor, m.eye);
    half3 podColor = lerp(_PodDim.rgb, _PodColor.rgb, saturate(_RegenGlow));
    podColor = lerp(podColor, _PodDim.rgb * 0.6, m.podDark);
    podColor = lerp(podColor, half3(1.0, 1.0, 1.0), m.podLight * 0.7);
    podColor = lerp(podColor, half3(1.0, 1.0, 1.0), saturate(_HealPulse) * 0.7);
    color = lerp(color, podColor, m.pod);
#ifdef BLOCK_FACE_RECT
    color = lerp(color, _SweatColor.rgb, m.sweat);
#endif

    return color;
}

#endif
