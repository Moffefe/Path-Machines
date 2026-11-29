using System;



namespace CrazePath
{
    [Serializable]
    public class ProgressLog
    {
        public DateTime DateTime
        {
            get { return new DateTime(ticks); }
        }

        public string name;
        public string body;
        public bool   sessionOnly;
        public long   ticks;



        public ProgressLog(string name,
                           string body      = "",
                           bool sessionOnly = false)
        {
            this.name        = name;
            this.body        = body;
            this.sessionOnly = sessionOnly;
            ticks            = DateTime.Now.Ticks;
        }

        public void SetTime()
        {
            ticks = DateTime.Now.Ticks;
        }
    }
}