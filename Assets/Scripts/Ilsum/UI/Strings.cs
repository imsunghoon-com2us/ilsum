using System.Text;

namespace Ilsum
{
    /// <summary>
    /// 게임에서 쓰는 모든 한글/특수 문자열. TMP 폰트 아틀라스에 미리 구울 글자 목록의 단일 출처다.
    /// 문자열을 추가하면 반드시 All 에도 포함시킬 것 (에디터 메뉴 Ilsum/Build Font Asset 이 이 목록을 사용).
    /// </summary>
    public static class Strings
    {
        public const string Title = "일섬";
        public const string Stamp = "一閃";
        public const string Start = "시작";
        public const string Retry = "다시 도전";
        public const string Fallen = "쓰러졌다";
        public const string StatWave = "도달 웨이브";
        public const string StatKill = "처치";
        public const string StatLevel = "레벨";
        public const string Boss = "보스";
        public const string BossBanner = "거대한 적이 나타난다";
        public const string ClearBanner = "잠시 숨을 고른다";
        public const string BossKilled = "보스 처치!";
        public const string JustParry = "저스트 패링!";
        public const string UpAtkText = "공격력 UP";
        public const string UpSpdText = "공격 속도 UP";
        public const string UpHpText = "체력 UP";
        public const string UpAtk = "공격력 강화";
        public const string UpSpd = "공격 속도";
        public const string UpHp = "최대 체력";
        public const string HintLeft = "◀ 왼쪽 드래그\n이동";
        public const string HintRight = "탭 · 콤보 공격\n스와이프 · 회피 / 패링 ▶";
        public const string HowMoveKey = "왼쪽 드래그";
        public const string HowMove = "가상 조이스틱으로 이동";
        public const string HowAtkKey = "오른쪽 탭";
        public const string HowAtk = "연속 탭으로 가로 베기 → 세로 베기 → 회전 베기";
        public const string HowDashKey = "오른쪽 스와이프";
        public const string HowDash = "방향으로 회피. 붉은 경고가 번쩍일 때 스와이프하면 저스트 패링";

        /// <summary>폰트 아틀라스에 포함할 전체 글자 (ASCII + 위 문자열).</summary>
        public static string All()
        {
            var sb = new StringBuilder();
            for (char c = ' '; c <= '~'; c++) sb.Append(c);
            sb.Append(Title).Append(Stamp).Append(Start).Append(Retry).Append(Fallen)
              .Append(StatWave).Append(StatKill).Append(StatLevel).Append(Boss).Append(BossBanner)
              .Append(ClearBanner).Append(BossKilled).Append(JustParry).Append(UpAtkText).Append(UpSpdText)
              .Append(UpHpText).Append(UpAtk).Append(UpSpd).Append(UpHp).Append(HintLeft).Append(HintRight)
              .Append(HowMoveKey).Append(HowMove).Append(HowAtkKey).Append(HowAtk).Append(HowDashKey).Append(HowDash);
            return sb.ToString();
        }
    }
}
