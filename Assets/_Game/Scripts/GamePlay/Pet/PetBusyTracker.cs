using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    // Đếm việc đang chiếm pet (anim một lần, talent). Reset đổi generation để End của lượt cũ không trừ lượt mới.
    public sealed class PetBusyTracker
    {
        private int _count;
        private int _generation;

        public bool IsBusy => _count > 0;

        public int Begin()
        {
            _count++;
            return _generation;
        }

        public void End(int generation)
        {
            if (generation == _generation && _count > 0)
                _count--;
        }

        public void Reset()
        {
            _count = 0;
            _generation++;
        }
    }

    public static class PetSafeRun
    {
        public static async UniTask RunAsync(Func<UniTask> action)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
