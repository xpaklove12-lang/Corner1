using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상자에서 꺼내 판독기 앞에 놓은 유리병. 눈을 판독기에 넣을 때까지 깜빡인다. 병을 눌러도 판독기를 누른 것과 같다.
    /// </summary>
    public class EyeJar : FieldInteractable
    {
        [Header("연결")]
        [Tooltip("병의 눈을 넣을 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("상자를 열어 보는 화면. 닫힌 뒤에 병이 책상에 놓인다")]
        [SerializeField] private ParcelWindow _parcelWindow;

        [Header("그림")]
        [Tooltip("책상에 놓인 병 그림")]
        [SerializeField] private SpriteRenderer _jar;
        [Tooltip("평소의 병")]
        [SerializeField] private Sprite _idleLook;
        [Tooltip("깜빡일 때 번갈아 보이는 병")]
        [SerializeField] private Sprite _blinkLook;
        [Tooltip("한 번 깜빡이는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _blinkSeconds = 1f;

        private float _time;

        public override string Verb => _reader.Verb;
        public override bool Available => _reader.CanInsert;
        /// <summary>판독기를 골라도 되므로 직접 가리켰을 때만 고른다</summary>
        public override bool PointOnly => true;

        void Update()
        {
            bool shown = ParcelProgress.Eye == ParcelProgress.EyeStage.OnDesk && !_parcelWindow.IsOpen;
            _jar.enabled = shown;
            _time = shown ? _time + Time.deltaTime : 0f;
            _jar.sprite = Mathf.Repeat(_time / _blinkSeconds, 1f) < 0.5f ? _idleLook : _blinkLook;
        }

        /// <summary>
        /// 병의 눈을 판독기에 넣는다.
        /// flow를 사용하며, 판독기에 든 눈을 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow) => _reader.Interact(flow);
    }
}
