using System.Collections.Generic;
using GSM.Ads;

namespace GSM.Ads.AdOuthouse
{
    public class AdOuthouseModel
    {
        private List<IAdsInterface> _outHouseControllers = new List<IAdsInterface>();

        public void AddOutHouseController(IAdsInterface controller)
        {
            if (!_outHouseControllers.Contains(controller))
            {
                _outHouseControllers.Add(controller);
            }
        }

        public List<IAdsInterface> GetOutHouseControllers()
        {
            return _outHouseControllers;
        }
    }
}
