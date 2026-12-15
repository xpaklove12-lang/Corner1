using System;
using System.Text;

using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 한글을 두벌식 자판에서 누르는 자모의 순서로 풀고 다시 글로 모은다.
    /// 윈도우의 한/영 상태와 상관없이 한글을 치고, 글자가 완성되기 전에도 비교할 수 있게 한다.
    /// </summary>
    public static class HangulKeys
    {
        private const char FIRST = '가';
        private const char LAST = '힣';
        private const int VOWEL_COUNT = 21;
        private const int FINAL_COUNT = 28;
        private const string INITIALS = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

        // 자판 A부터 Z까지의 자모. 시프트를 누르면 달라지는 일곱 글자는 따로 바꾼다.
        private const string LETTERS = "ㅁㅠㅊㅇㄷㄹㅎㅗㅑㅓㅏㅣㅡㅜㅐㅔㅂㄱㄴㅅㅕㅍㅈㅌㅛㅋ";
        private const string PLAIN = "ㅂㅈㄷㄱㅅㅐㅔ";
        private const string SHIFTED = "ㅃㅉㄸㄲㅆㅒㅖ";

        // 모음과 받침을 누르는 순서로 푼 것. 순서는 유니코드 한글과 같다.
        private static readonly string[] _vowels =
        {
            "ㅏ", "ㅐ", "ㅑ", "ㅒ", "ㅓ", "ㅔ", "ㅕ", "ㅖ", "ㅗ", "ㅗㅏ", "ㅗㅐ", "ㅗㅣ", "ㅛ", "ㅜ", "ㅜㅓ", "ㅜㅔ", "ㅜㅣ", "ㅠ", "ㅡ", "ㅡㅣ", "ㅣ",
        };
        private static readonly string[] _finals =
        {
            "", "ㄱ", "ㄲ", "ㄱㅅ", "ㄴ", "ㄴㅈ", "ㄴㅎ", "ㄷ", "ㄹ", "ㄹㄱ", "ㄹㅁ", "ㄹㅂ", "ㄹㅅ", "ㄹㅌ", "ㄹㅍ", "ㄹㅎ",
            "ㅁ", "ㅂ", "ㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ",
        };

        private static readonly StringBuilder _keys = new StringBuilder();
        private static readonly StringBuilder _text = new StringBuilder();

        /// <summary>
        /// 자판의 글자 키를 자모로 바꾼다.
        /// key와 shift를 사용하며, 자모(글자 키가 아니면 '\0')를 반환한다.
        /// </summary>
        public static char FromKey(Key key, bool shift)
        {
            if (key < Key.A || key > Key.Z) return '\0';
            char jamo = LETTERS[key - Key.A];
            int at = shift ? PLAIN.IndexOf(jamo) : -1;
            return at >= 0 ? SHIFTED[at] : jamo;
        }

        /// <summary>
        /// 글을 누르는 자모의 순서로 푼다. 한글이 아닌 글자는 소문자로 바꿔 그대로 둔다.
        /// text를 사용하며, 푼 글을 반환한다.
        /// </summary>
        public static string ToKeys(string text)
        {
            _keys.Clear();
            foreach (char c in text)
            {
                if (c < FIRST || c > LAST)
                {
                    _keys.Append(char.ToLowerInvariant(c));
                    continue;
                }
                int code = c - FIRST;
                _keys.Append(INITIALS[code / (VOWEL_COUNT * FINAL_COUNT)]);
                _keys.Append(_vowels[code / FINAL_COUNT % VOWEL_COUNT]);
                _keys.Append(_finals[code % FINAL_COUNT]);
            }
            return _keys.ToString();
        }

        /// <summary>
        /// 누른 자모를 글자로 모은다. 아직 글자가 되지 않은 자모는 그대로 남긴다.
        /// keys를 사용하며, 모은 글을 반환한다.
        /// </summary>
        public static string ToText(string keys)
        {
            _text.Clear();
            int at = 0;
            while (at < keys.Length)
            {
                int initial = INITIALS.IndexOf(keys[at]);
                int vowel = VowelAt(keys, initial < 0 ? at : at + 1, out int vowelLength);
                if (vowel < 0)
                {
                    _text.Append(keys[at++]);
                    continue;
                }
                if (initial < 0)
                {
                    // 첫소리 없이 친 모음은 홀로 남긴다.
                    _text.Append((char)('ㅏ' + vowel));
                    at += vowelLength;
                    continue;
                }
                at += 1 + vowelLength;
                int final = FinalAt(keys, at, out int finalLength);
                at += finalLength;
                _text.Append((char)(FIRST + (initial * VOWEL_COUNT + vowel) * FINAL_COUNT + final));
            }
            return _text.ToString();
        }

        /// <summary>
        /// 그 자리에서 시작하는 모음을 찾는다. 두 번 눌러 만드는 모음을 먼저 본다.
        /// keys와 at을 사용하며, 모음 번호(없으면 -1)를 반환하고 length에 누른 수를 쓴다.
        /// </summary>
        private static int VowelAt(string keys, int at, out int length)
        {
            for (length = 2; length > 0; length--)
            {
                if (at + length > keys.Length) continue;
                int vowel = Array.IndexOf(_vowels, keys.Substring(at, length));
                if (vowel >= 0) return vowel;
            }
            return -1;
        }

        /// <summary>
        /// 그 자리에서 시작하는 받침을 찾는다. 바로 뒤에 모음이 오는 자음은 다음 글자의 첫소리이므로 받침으로 쓰지 않는다.
        /// keys와 at을 사용하며, 받침 번호(없으면 0)를 반환하고 length에 누른 수를 쓴다.
        /// </summary>
        private static int FinalAt(string keys, int at, out int length)
        {
            for (length = 2; length > 0; length--)
            {
                if (at + length > keys.Length || VowelAt(keys, at + length, out _) >= 0) continue;
                int final = Array.IndexOf(_finals, keys.Substring(at, length));
                if (final > 0) return final;
            }
            return 0;
        }
    }
}
