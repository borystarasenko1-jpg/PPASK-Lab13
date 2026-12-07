using System;

namespace BuildingControl.Components.Controls
{
    public sealed class Device : IActuator
    {
        public string Name { get; private set; }
        public bool IsOn { get; private set; }

        public Device(string name)
        {
            Name = name;
        }

        public void SetState(bool isOn)
        {
            IsOn = isOn;
        }

        // Стан змінюється лише через TurnOn / TurnOff
        public void TurnOn()
        {
            IsOn = true;
            Console.WriteLine("{0}: увімкнено (turned on).", Name);
        }

        public void TurnOff()
        {
            IsOn = false;
            Console.WriteLine("{0}: вимкнено (turned off).", Name);
        }

        public void ShowState()
        {
            Console.WriteLine("{0} — {1}", Name, IsOn ? "увімкнено" : "вимкнено");
        }
    }
}