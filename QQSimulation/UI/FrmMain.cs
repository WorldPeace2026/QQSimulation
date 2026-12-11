using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Sunny.UI;
using QQSimulation.Utils;
using QQSimulation.UI;

namespace QQSimulation
{
    public partial class FrmMain : UIForm
    {
        public string currentUser;
        public SocketNetwork _socketNetwork;

        public FrmMain(string user)
        {
            InitializeComponent();
            currentUser = user;
            this.Text = "即时通讯主控台 — 当前用户：" + currentUser;
            _socketNetwork = new SocketNetwork();

            try
            {
                _socketNetwork.ConnectToServer(Config.ServerHost, Config.ServerPort);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "提示：服务端暂未启动，当前处于本地离线浏览模式。\n详细信息：" + ex.Message,
                    "连接状态提示");
            }
        }

        private void FrmMain_Load(object sender, EventArgs e)
        {
            listFriends.Items.Clear();
            try
            {
                List<string> friends = DbHelper.GetFriendList(currentUser);
                foreach (string friendId in friends)
                {
                    listFriends.Items.Add(friendId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("获取联系人列表失败：" + ex.Message);
            }
        }

        public void SendMessageToDevice(string msg)
        {
            try
            {
                _socketNetwork.SendMessage(msg);
            }
            catch (Exception ex)
            {
                MessageBox.Show("消息发送失败：" + ex.Message, "通信提示");
            }
        }

        private void listFriends_DoubleClick(object sender, EventArgs e)
        {
            if (this.listFriends.SelectedItem == null)
            {
                return;
            }

            string selectedName = this.listFriends.SelectedItem.ToString();
            FrmChat frmChat = new FrmChat(selectedName, this.SendMessageToDevice, this._socketNetwork)
            {
                TopLevel = false,
                FormBorderStyle = FormBorderStyle.None,
                Dock = DockStyle.Fill,
                ShowTitle = false
            };

            foreach (Control item in this.panelContainer.Controls)
            {
                item.Dispose();
            }
            this.panelContainer.Controls.Clear();
            this.panelContainer.Controls.Add(frmChat);
            frmChat.Show();
        }

        private void panelContainer_Click(object sender, EventArgs e)
        {
        }
    }
}
