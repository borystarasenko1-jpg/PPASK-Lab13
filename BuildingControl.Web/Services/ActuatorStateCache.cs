using System.Collections.Concurrent;
using BuildingControl.Web.Models;

namespace BuildingControl.Web.Services
{
    public sealed class ActuatorStateCache
    {
        private readonly ConcurrentDictionary<string, ActuatorState> _states = new();

        public void Update(ActuatorState state)
        {
            _states[state.Topic] = state;
        }

        public List<ActuatorState> GetAll()
        {
            return _states.Values.OrderBy(s => s.Topic).ToList();
        }
    }
}