using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;
using System.Windows;
using System.Runtime.Serialization;

namespace KailleraClient.Hotkeys
{
    public class ShowGameListHotkey : HotKey
    {
        public ShowGameListHotkey(string name, Key key, ModifierKeys modifiers, bool enabled)
            : base(key, modifiers, enabled)
        {
            Name = name;
        }

        private string _name;

        public string Name
        {
            get { return _name; }
            set
            {
                if (value != _name)
                {
                    _name = value;
                    OnPropertyChanged(_name);
                }
            }
        }

        protected override void OnHotKeyPress()
        {
            KailleraWindowManager.GetInstance().ShowGameListWindow();
        }


        protected ShowGameListHotkey(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            Name = info.GetString("ShowGameListHotkey");
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);

            info.AddValue("ShowGameListHotkey", Name);
        }
    }
}
