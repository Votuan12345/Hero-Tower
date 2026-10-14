using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "Relic_ForbiddenPower", menuName = "HeroTower/Relic/Effects/Forbidden Power")]
    public class ForbiddenPowerRelicSO : RelicDataSO
    {
        [SerializeField] private float borrowPercent = 100f;
        [SerializeField, Min(1)] private int nodesToRepay = 5;
        [SerializeField] private float debtMultiplier = 3f;

        public float BorrowPercent => borrowPercent;
        public int NodesToRepay => nodesToRepay;
        public float DebtMultiplier => debtMultiplier;

        public override RelicRuntime CreateRuntime() => new ForbiddenPowerRelic(this);

        public override string FormatDescription(int currentPower)
        {
            if (string.IsNullOrEmpty(description))
                return description;

            return description.Replace("{X}", RelicMath.Scale(currentPower, borrowPercent / 100f).ToString());
        }

        public override string GetGenericDescription() =>
            string.IsNullOrEmpty(description) ? description : description.Replace("{X}", $"{borrowPercent}%");

        public override int InitialCounter => nodesToRepay;
    }

    // Vay Power ngay; sau 5 node có tương tác khác nhau (D16), về Idle thì trả Borrowed × 3 (Power tối thiểu 1).
    public class ForbiddenPowerRelic : RelicRuntime, IRelicInstantEffect, IOnNodeInteracted, IOnIdleSettled,
        IOnRevived, IRelicCountdown, IRelicDescriptionCounter
    {
        // Số node còn lại trước khi trả nợ; đã trả = 0.
        public int DescriptionCounter => IsCountdownActive ? _remaining : 0;

        private readonly ForbiddenPowerRelicSO _data;
        private readonly HashSet<string> _countedNodes = new();
        private int _remaining;
        private bool _repaid;

        public ForbiddenPowerRelic(ForbiddenPowerRelicSO data) : base(data)
        {
            _data = data;
        }

        public int Borrowed { get; private set; }
        public bool IsCountdownActive => Borrowed > 0 && !_repaid;
        public int CountdownRemaining => _remaining;

        public RelicPowerChange Apply(in RelicActionContext ctx)
        {
            Borrowed = RelicMath.Scale(ctx.CurrentPower, _data.BorrowPercent / 100f);
            _remaining = _data.NodesToRepay;
            _countedNodes.Clear();
            return new RelicPowerChange(Borrowed);
        }

        public void OnNodeInteracted(in NodeContext ctx)
        {
            if (!IsCountdownActive || _remaining <= 0) return;
            if (_countedNodes.Add(ctx.Key))
                _remaining--;
        }

        public RelicPowerChange OnIdleSettled(in RelicActionContext ctx)
        {
            if (!IsCountdownActive || _remaining > 0)
                return RelicPowerChange.None;

            _repaid = true;
            int debt = RelicMath.Scale(Borrowed, _data.DebtMultiplier);
            return new RelicPowerChange(Mathf.Max(1, ctx.CurrentPower - debt) - ctx.CurrentPower);
        }

        public void OnRevived()
        {
            if (!IsCountdownActive) return;

            _remaining = _data.NodesToRepay;
            _countedNodes.Clear();
        }
    }
}
