using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Flappy_Bird_Game
{
    public partial class Form1 : Form
    {
        int pipeSpeed = 8;

        int gravity = 10;

        int score = 0;

        List<PictureBox> pipePairs = new List<PictureBox>();








        public Form1()
        {
            InitializeComponent();
        }

        private void gameTimerEvent(object sender, EventArgs e)
        {
            flappyBırd.Top += gravity;
            pipeBottom.Left -= pipeSpeed;
            pipeTop.Left -= pipeSpeed;
            scoreText.Text = " SCORE : " + score;

            if (pipeBottom.Left < -50)
            {
                pipeBottom.Left = 1050; // %30 daha sık gelsin
                pipeTop.Left = pipeBottom.Left; // Üst boruyu alt boruya hizala
                score++;
            }

            if (flappyBırd.Bounds.IntersectsWith(pipeBottom.Bounds) ||
                flappyBırd.Bounds.IntersectsWith(pipeTop.Bounds) ||
                flappyBırd.Bounds.IntersectsWith(ground.Bounds))
            {
                endGame();
            }

            if (score > 5)
            {
                pipeSpeed = 18;
            }
        }
       
        private void gamekeyisdown(object sender, KeyEventArgs e)
        {

            if(e.KeyCode == Keys.Space)
            {
                gravity = -10;
            }

        }

        private void gamekeyisup(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                gravity = 10;
            }

        }
        private void Form1_Load(object sender, EventArgs e)
        {
            pipePairs.Add(pipeTop);
            pipePairs.Add(pipeBottom);

            // Yeni boru çiftleri ekleyelim
            PictureBox pipeTop2 = new PictureBox();
            PictureBox pipeBottom2 = new PictureBox();

            // Görsel, boyut ve konum ayarlarını yap
            pipeTop2.Image = pipeTop.Image;
            pipeBottom2.Image = pipeBottom.Image;
            pipeTop2.Size = pipeTop.Size;
            pipeBottom2.Size = pipeBottom.Size;

            pipeTop2.Left = 1800;
            pipeBottom2.Left = 1800;
            pipeTop2.Top = pipeTop.Top;
            pipeBottom2.Top = pipeBottom.Top;

            this.Controls.Add(pipeTop2);
            this.Controls.Add(pipeBottom2);

            pipePairs.Add(pipeTop2);
            pipePairs.Add(pipeBottom2);
        }

        private void endGame()
        {
            gameTimer.Stop();
            scoreText.Text +="  GAME OVER ";
        }
    }
}



