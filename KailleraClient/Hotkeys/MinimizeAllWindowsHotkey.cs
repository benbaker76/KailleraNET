using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;
using System.Windows;
using System.Runtime.Serialization;

namespace KailleraClient.Hotkeys
{
    public class MinimizeAllWindowsHotkey : HotKey
    {
        public MinimizeAllWindowsHotkey(string name, Key key, ModifierKeys modifiers, bool enabled)
            : base(key, modifiers, enabled)
        {
            Name = name;
        }

        private string name;
        public string Name
        {
            get { return name; }
            set
            {
                if (value != name)
                {
                    name = value;
                    OnPropertyChanged(name);
                }
            }
        }

        protected override void OnHotKeyPress()
        {
            KailleraWindowManager.GetInstance().ToggleMinimize();
        }


        protected MinimizeAllWindowsHotkey(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            Name = info.GetString("MinimizeAllWindowsHotkey");
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);

            info.AddValue("MinimizeAllWindowsHotkey", Name);
        }
    }
}
