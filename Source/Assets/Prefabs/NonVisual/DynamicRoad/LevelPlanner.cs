using SimpleJSON;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class LevelPlanner : Singleton<LevelPlanner>
    {
        public class ProgressLog
        {
            public DateTime DateTime
            {
                get { return new DateTime(ticks); }
            }

            public string name;
            public object body;
            public long   ticks;



            public ProgressLog(string name, object body = null)
            {
                this.name = name;
                this.body = body;
                ticks     = DateTime.Now.Ticks;
            }
        }



        public static event Action LevelCurveChange;

        public float Difficulty
        {
            get;
            protected set;
        }
        public int SegmentCount
        {
            get;
            protected set;
        }
        public float Duration
        {
            get;
            protected set;
        }
        public float Speed
        {
            get;
            protected set;
        }



        #region
        public void OnSegmentSpawn(DynamicRoad dynamicRoad, Segment segment)
        {
            // Dodajemy nowy segment.
            // Miejsca zajete oznaczamy 'w', wolne 'f'
            char[][] newSowing = new char[segment.plans.Count][];

            for (int i = 0; i < segment.plans.Count; ++i)
            {
                if (segment.plans[i].name == "")
                    continue;

                newSowing[i] = (char[])segment.plans[i].matrix.Clone();
            }

            sowings.Add(segment, newSowing);
        }
        public void OnSegmentUnspawn(DynamicRoad dynamicRoad, Segment segment)
        {
            sowings.Remove(segment);
        }
        #endregion

        public virtual string GetNextSegment(Segment lastSegment = null)
        {
            string result = null;

            Difficulty  = difficultyCurve.Evaluate(Duration);       // Aktualizacja krzywych poziomu
            emptyWeight = emptyCurve.Evaluate(Duration);            //
            Speed       = speedCurve.Evaluate(Duration);            //
            LevelCurveChange?.Invoke();                             //

            if (lastSegment == null)
            {
                result = DynamicRoad.Instance.Level + "Segment_Start";
            }
            else
            {
                SegmentConnection lastSegmentConnection = segmentConnectionsDict[lastSegment.name];
                bool canTurn = lastSegmentConnection.nexts.Contains(DynamicRoad.Instance.Level + "Segment_TL");

                if (lastSegment.transform.position.magnitude > 2000f)                                                       // Pilnujemy aby player nie wybyl za daleko
                {                                                                                                           //
                    if (canTurn)                                                                                            //
                    {                                                                                                       //
                        result = GetCornerSegment(lastSegment);                                                             //
                    }                                                                                                       //
                    else if (lastSegmentConnection.nexts.Contains(DynamicRoad.Instance.Level + "Segment_C_5"))              //
                    {                                                                                                       //
                        result = DynamicRoad.Instance.Level + "Segment_C_5";                                                //
                    }                                                                                                       //
                    else if (lastSegmentConnection.nexts.Contains(DynamicRoad.Instance.Level + "Segment_N_5"))              //
                    {                                                                                                       //
                        result = DynamicRoad.Instance.Level + "Segment_N_5";                                                //
                    }                                                                                                       //
                    else                                                                                                    //
                    {                                                                                                       //
                        int expandingIndex = lastSegmentConnection.nexts.FindIndex(element => element.Contains("_E_"));     //
                        if (expandingIndex != -1)                                                                           //
                            result = lastSegmentConnection.nexts[expandingIndex];                                           //
                    }                                                                                                       //
                }                                                                                                           //

                if (result == null)
                {
                    int weightsLength;
                    if (canTurn)
                    {
                        weights[0]    = straightWeight;
                        weights[1]    = cornerWeight;
                        weights[2]    = cornerWeight;
                        weightsLength = 3;
                    }
                    else
                    {
                        weights[0]    = straightWeight;
                        weightsLength = 1;
                    }

                    int randomIndex = ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand, weightsLength);
                    switch (randomIndex)
                    {
                        case 0:
                            weightsLength = lastSegmentConnection.nexts.Count;
                            for (int i = 0; i < weightsLength; ++i)
                            {
                                weights[i] = ToolBoxPath.EndsWithTurn(lastSegmentConnection.nexts[i]) ? 0f : 1f;
                                weights[i] *= segmentHistory.GetWeightMultiplier(lastSegmentConnection.nexts[i]);
                            }
                            randomIndex = ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand, weightsLength);
                            result = lastSegmentConnection.nexts[randomIndex];
                            break;

                        case 1:
                            result = DynamicRoad.Instance.Level + "Segment_TL";
                            break;

                        case 2:
                            result = DynamicRoad.Instance.Level + "Segment_TR";
                            break;
                    }
                }
            }

            ++SegmentCount;
            segmentHistory.Append(result);
            return result;
        }

        public virtual void GetDynamics(Segment segment, int startIndex, int index, out List<string> dynamics, out List<int> paths)
        {
            dynamics = new List<string>();
            paths    = new List<int>();

            char[][] sowing = sowings[segment];
            int toSow       = Array.IndexOf(sowing[index], 'f');
            while (toSow != -1)
            {
                weights[0]        = emptyWeight;
                weights[1]        = obstacleWeight;
                weights[2]        = DynamicRoad.Instance.Road.roadPoints[startIndex + index].distance - lastItemDistance < itemDistance ? itemWeight_0 : itemWeight_1;
                int weightsLength = 3;

                int randomIndex = ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand, weightsLength);
                switch (randomIndex)
                {
                    case 0:         // Przeznaczeniem tego miejsca
                        break;      // jest pozostac postym

                    case 1:                                                                                                 // Probujemy ustawic w tym miejscu przeszkode
                        for (int i = 0; i < obstacles.Count; ++i)                                                           //
                            weights[i] = CheckObstacle(sowing, index, toSow, segment, obstacles[i]) ? 1f : 0f;              //
                        weightsLength = obstacles.Count;                                                                    //
                                                                                                                            //
                        randomIndex = ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand, weightsLength);    //
                        if (randomIndex != -1)                                                                              //
                        {                                                                                                   //
                            Obstacle obstacle = obstacles[randomIndex];                                                     //
                            dynamics.Add(obstacle.obstacle);                                                                //
                            paths.Add(toSow);                                                                               //
                                                                                                                            //
                            for (int i = 0; i < obstacle.matrix.Length; ++i)                                                //
                            {                                                                                               //
                                for (int j = 0; j < obstacle.matrix[i].Length; ++j)                                         //
                                    sowing[i + index][j + toSow] = obstacle.matrix[i][j];                                   //
                            }                                                                                               //
                        }                                                                                                   //
                        break;                                                                                              //

                    case 2:                                                                                                 // Probujemy ustawic w tym miejscu item
                        for (int i = 0; i < items.Count; ++i)                                                               //
                        {                                                                                                   //
                            weights[i] = CheckItem(sowing, index, toSow, items[i]) ? 1f : 0f;                               //
                            weights[i] *= itemHistory.GetWeightMultiplier(items[i].item);                                   //
                        }                                                                                                   //
                        weightsLength = items.Count;                                                                        //
                                                                                                                            //
                        randomIndex = ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand, weightsLength);    //
                        if (randomIndex != -1)                                                                              //
                        {                                                                                                   //
                            itemHistory.Append(items[randomIndex].item);                                                    //
                            lastItemDistance = DynamicRoad.Instance.Road.roadPoints[startIndex + index].distance;           //
                            dynamics.Add(items[randomIndex].item);                                                          //
                            paths.Add(toSow);                                                                               //
                            sowing[index][toSow] = 'i';                                                                     //
                        }                                                                                                   //
                        break;                                                                                              //
                }

                if (sowing[index][toSow] == 'f')
                {
                    weights[0]    = 1f;
                    weights[1]    = 3f;
                    weightsLength = 2;

                    randomIndex = ToolBox.GetRandomWeightedIndex(weights, null, weightsLength);
                    switch (randomIndex)
                    {
                        case 0:
                        {
                            for (int i = 0; i < items.Count; ++i)
                                weights[i] = items[i].small ? 1f : 0f;
                            weightsLength = items.Count;

                            randomIndex = ToolBox.GetRandomWeightedIndex(weights, null, weightsLength);
                            if (randomIndex != -1)
                            {
                                dynamics.Add(items[randomIndex].item);
                                paths.Add(toSow);
                                sowing[index][toSow] = 'm';
                            }
                            break;
                        }

                        case 1:
                            break;
                    }
                }

                if (sowing[index][toSow] == 'f')        // Fallback do miejsca postego
                    sowing[index][toSow] = '0';         //

                toSow = Array.IndexOf(sowing[index], 'f');
            }
        }


        #region Progress
        public virtual ProgressLog GetProgressLog(string name)
        {
            return progressLogs.FindLast(element => element.name == name);
        }
        public virtual List<ProgressLog> GetProgressLogs(string name)
        {
            return progressLogs.FindAll(element => element.name == name);
        }
        public virtual void AddProgressLog(ProgressLog log)
        {
            progressLogs.Add(log);
        }
        public virtual void AddUniqueProgressLog(ProgressLog log)
        {
            int index = progressLogs.FindIndex(element => element.name == log.name);
            if (index == -1)
                progressLogs.Add(log);
            else
                progressLogs[index] = log;
        }
        public virtual void RemoveProgressLogs(string name)
        {
            progressLogs.RemoveAll(element => element.name == name);
        }
        #endregion

        public char[] GetSowingRow(Segment segment, int index)
        {
            return sowings[segment][index];
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Serializable]
        protected class SegmentConnection
        {
            public string       segment;
            public List<string> nexts;

            public SegmentConnection(string segment, List<string> nexts)
            {
                this.segment = segment;
                this.nexts   = nexts;
            }
        }

        [Serializable]
        protected class Obstacle
        {
            public enum Anchor
            {
                None,
                Left,
                Right,
                Both
            }

            public string   obstacle;
            public float    minDifficulty;
            public float    maxDifficulty;
            public Anchor   anchor;
            public char[][] matrix;
            public string   matrixSerialized;

            public Obstacle(string obstacle, float minDifficulty, float maxDifficulty, Anchor anchor, string matrixSerialized)
            {
                this.obstacle         = obstacle;
                this.minDifficulty    = minDifficulty;
                this.maxDifficulty    = maxDifficulty;
                this.anchor           = anchor;
                this.matrixSerialized = matrixSerialized;
            }

            public void Deserialize()
            {
                JSONArray node = JSON.Parse(matrixSerialized).AsArray;
                matrix = new char[node.Count][];
                for (int i = 0; i < node.Count; ++i)
                    matrix[i] = node[i].AsStringArray.Select(element => element[0]).ToArray();
            }
        }

        [Serializable]
        protected class Item
        {
            public string item;
            public float  minDifficulty;
            public float  maxDifficulty;
            public bool   small;

            public Item(string item)
            {
                this.item     = item;
                minDifficulty = -1f;
                maxDifficulty = -1f;
                small         = true;
            }

            public Item(string item, float minDifficulty, float maxDifficulty)
            {
                this.item          = item;
                this.minDifficulty = minDifficulty;
                this.maxDifficulty = maxDifficulty;
                small              = false;
            }
        }



        [SerializeField] [HideInInspector] protected List<SegmentConnection> segmentConnections;
        [SerializeField] [HideInInspector] protected List<Obstacle>          obstacles;
        [SerializeField] [HideInInspector] protected List<Item>              items;
        [SerializeField] protected float                                     straightWeight;        // Segment weights
        [SerializeField] protected float                                     cornerWeight;          //
        [SerializeField] protected AnimationCurve                            difficultyCurve;           // Level change curves
        [SerializeField] protected AnimationCurve                            emptyCurve;                //
        [SerializeField] protected AnimationCurve                            speedCurve;                //
        [SerializeField] protected float                                     emptyWeight;                   // Subsegment weights
        [SerializeField] protected float                                     obstacleWeight;                //
        [SerializeField] protected float                                     itemWeight_0;                  //
        [SerializeField] protected float                                     itemWeight_1;                  //
        [SerializeField] protected float                                     itemDistance;                  //

        protected Dictionary<Segment, char[][]> sowings;
        protected List<ProgressLog>             progressLogs;
        protected float[]                       weights;
        protected LevelPlannerHistory           itemHistory;
        protected float                         lastItemDistance;
        protected LevelPlannerHistory           segmentHistory;
        protected Dictionary<string, SegmentConnection> segmentConnectionsDict;



        protected override void Awake()
        {
            obstacles.ForEach(element => element.Deserialize());
            weights = new float[64];
            segmentConnectionsDict = segmentConnections.ToDictionary(element => element.segment);
            base.Awake();
        }

        void OnEnable()
        {
            Difficulty   = 0f;
            SegmentCount = 0;
            Duration     = 0f;

            sowings          = new();
            progressLogs     = new();
            itemHistory      = new(2);
            lastItemDistance = 0f;
            segmentHistory   = new(3);

            DynamicRoad.OnSegmentSpawn   += OnSegmentSpawn;
            DynamicRoad.OnSegmentUnspawn += OnSegmentUnspawn;
        }

        void OnDisable()
        {
            DynamicRoad.OnSegmentSpawn   -= OnSegmentSpawn;
            DynamicRoad.OnSegmentUnspawn -= OnSegmentUnspawn;
        }

        void Update()
        {
            Duration += Time.deltaTime;
        }

        protected string GetCornerSegment(Segment lastSegment)
        {
            string result = null;

            Vector3 toWorldOrigin = -lastSegment.transform.position.normalized;
            Transform points      = lastSegment.transform.Find("Points");
            Transform lastPoint   = points.GetChild(points.childCount - 1);

            if (Vector3.Dot(toWorldOrigin, lastPoint.forward) < 0.0f)
            {
                if (Vector3.Dot(toWorldOrigin, -lastPoint.transform.right) > 0.0f)
                    result = DynamicRoad.Instance.Level + "Segment_TL";
                else
                    result = DynamicRoad.Instance.Level + "Segment_TR";
            }

            return result;
        }

        protected int ScanPass(char[] sowingRow, int from, int to, int direction)       // Skanuje pola na lewo/prawo od 'from'
        {                                                                               //      Gdy od razu natknie sie na krawedz drogi => 0
            int result = 0;                                                             //      Gdy natknie się na 'p'                   => 1
                                                                                        //      Gdy znajdze same 'o'                     => 2
            for (int j = from; j != to; j += direction)                                 //      Gdy natknie sie na f|0|i|j|s             => 3
            {                                                                           //
                if (sowingRow[j] == 'w')                                                //
                    break;                                                              //
                                                                                        //
                if (sowingRow[j] == 'p')                                                //
                {                                                                       //
                    result = 1;                                                         //
                    break;                                                              //
                }                                                                       //
                                                                                        //
                if (sowingRow[j] == 'o')                                                //
                {                                                                       //
                    result = 2;                                                         //
                }                                                                       //
                else                                                                    //
                {                                                                       //
                    result = 3;                                                         //
                    break;                                                              //
                }                                                                       //
            }                                                                           //
                                                                                        //
            return result;                                                              //
        }                                                                               //

        protected int ScanItem(char[] sowingRow, int from, int to, int direction)       // Skanuje pola na lewo/prawo od 'from'
        {                                                                               //      Gdy brak                                        => 0
            int result = 0;                                                             //      Gdy natknie sie na cos co powinien zebrac gracz => 1
                                                                                        //
            for (int j = from; j != to; j += direction)                                 //
            {                                                                           //
                if (sowingRow[j] == 'i' ||                                              //
                    sowingRow[j] == 's')                                                //
                {                                                                       //
                    result = 1;                                                         //
                    break;                                                              //
                }                                                                       //
            }                                                                           //
                                                                                        //
            return result;                                                              //
        }                                                                               //

        protected int ScanPocket(char[] sowingRow, int from, int to, int direction)     // Skanuje pola na lewo/prawo od 'from'
        {                                                                               //      Gdy brak                                  => 0
            int result = 0;                                                             //      Gdy natknie sie na kieszeniowa przeszkode => 1
                                                                                        //
            for (int j = from; j != to; j += direction)                                 //
            {                                                                           //
                if (sowingRow[j] == 'p')                                                //
                {                                                                       //
                    result = 1;                                                         //
                    break;                                                              //
                }                                                                       //
            }                                                                           //
                                                                                        //
            return result;                                                              //
        }                                                                               //

        protected int ScanWidth(char[] sowingRow, int from, int to, int direction)
        {
            int result = 0;

            for (int j = from; j != to; j += direction)
            {
                if (sowingRow[j] == 'o' || sowingRow[j] == 'p')
                    ++result;
                else
                    break;
            }

            return result;
        }

        protected bool CheckObstacle(char[][] sowing, int index, int toSow, Segment segment, Obstacle obstacle)
        {
            if (Difficulty < obstacle.minDifficulty                      ||
                Difficulty > obstacle.maxDifficulty                      ||
                sowing[index].Length < toSow + obstacle.matrix[0].Length ||
                sowing.Length < index + obstacle.matrix.Length)
            {
                return false;
            }

            int boundaryLeft  = toSow;
            int boundaryRight = toSow + (obstacle.matrix[0].Length - 1);

            bool CheckLeft()                                                                                                                // W przypadku przeszkod zakotwiczonych z lewej/prawej
            {                                                                                                                               // strony, sprawdzamy czy jest to mozliwe
                for (int i = index; i < index + obstacle.matrix.Length; ++i)                                                                //
                {                                                                                                                           //
                    if (!(segment.plans[i].anchor && (boundaryLeft == 0 || sowing[i][boundaryLeft - 1] == 'w')))                            //
                        return false;                                                                                                       //
                }                                                                                                                           //
                                                                                                                                            //
                return true;                                                                                                                //
            }                                                                                                                               //
            bool CheckRight()                                                                                                               //
            {                                                                                                                               //
                for (int i = index; i < index + obstacle.matrix.Length; ++i)                                                                //
                {                                                                                                                           //
                    if (!(segment.plans[i].anchor && (boundaryRight == sowing[i].Length - 1 || sowing[i][boundaryRight + 1] == 'w')))       //
                        return false;                                                                                                       //
                }                                                                                                                           //
                                                                                                                                            //
                return true;                                                                                                                //
            }                                                                                                                               //
            switch (obstacle.anchor)                                                                                                        //
            {                                                                                                                               //
                case Obstacle.Anchor.Left:                                                                                                  //
                    if (!CheckLeft())                                                                                                       //
                        return false;                                                                                                       //
                    break;                                                                                                                  //
                case Obstacle.Anchor.Right:                                                                                                 //
                    if (!CheckRight())                                                                                                      //
                        return false;                                                                                                       //
                    break;                                                                                                                  //
                case Obstacle.Anchor.Both:                                                                                                  //
                    if (!CheckLeft() || !CheckRight())                                                                                      //
                        return false;                                                                                                       //
                    break;                                                                                                                  //
            }                                                                                                                               //

            for (int i = index; i < index + obstacle.matrix.Length; ++i)    // Sprawdzamy czy pola na ktorych
            {                                                               // ma znalezc sie przeszkoda sa wolne
                for (int j = boundaryLeft; j <= boundaryRight; ++j)         //
                {                                                           //
                    if (sowing[i][j] != 'f')                                //
                        return false;                                       //
                }                                                           //
            }                                                               //

            for (int i = index; i < index + obstacle.matrix.Length; ++i)
            {
                bool CheckWidth()
                {
                    int left  = ScanWidth(sowing[i], boundaryLeft  - 1,               -1, -1);
                    int right = ScanWidth(sowing[i], boundaryRight + 1, sowing[i].Length, +1);
                    int width = obstacle.matrix[i - index].Length + left + right;
                    return width <= 3;
                }



                if (obstacle.matrix[i - index].Contains('p'))
                {
                    int left  = ScanPass(sowing[i], boundaryLeft  - 1,               -1, -1);   // W przypadku przeszkod ktore moga zakieszonkowac gracza,
                    int right = ScanPass(sowing[i], boundaryRight + 1, sowing[i].Length, +1);   // obie strony musza byc przejezdne,
                    if (!(left == 3 && right == 3 ||                                            // lub z jednej strony moze byc krawedz drogi
                          left == 0 && right == 3 ||                                            //
                          left == 3 && right == 0))                                             //
                    {                                                                           //
                        return false;                                                           //
                    }                                                                           //

                    left  = ScanItem(sowing[i], boundaryLeft  - 1,               -1, -1);       // W przypadku przeszkod ktore moga zakieszonkowac gracza,
                    right = ScanItem(sowing[i], boundaryRight + 1, sowing[i].Length, +1);       // nie mozemy dawac w poblizu itemow, switchy...
                    if (left == 1 || right == 1)                                                //
                        return false;                                                           //

                    if (!CheckWidth())                                                          // Pilnujemy aby nie zrobic przeszkody szerszej niz 3 linie
                        return false;                                                           //
                }
                else if (obstacle.matrix[i - index].Contains('o'))
                {
                    int left  = ScanPass(sowing[i], boundaryLeft  - 1,               -1, -1);   // Nie-kieszeniowe przeszkody wymagaja aby
                    int right = ScanPass(sowing[i], boundaryRight + 1, sowing[i].Length, +1);   // minimum jedna strona byla przejezdna
                    if (!(left == 3 || right == 3))                                             //
                        return false;                                                           //

                    if (!CheckWidth())                                                          // Pilnujemy aby nie zrobic przeszkody szerszej niz 3 linie
                        return false;                                                           //
                }
            }

            return true;
        }

        protected bool CheckItem(char[][] sowing, int index, int toSow, Item item)
        {
            if (item.small                      ||
                Difficulty < item.minDifficulty ||
                Difficulty > item.maxDifficulty)
            {
                return false;
            }

            int left  = ScanPocket(sowing[index], toSow - 1,                   -1, -1);         // Nie mozemy dawac itemow w poblizu przeszkod kieszeniowych,
            int right = ScanPocket(sowing[index], toSow + 1, sowing[index].Length, +1);         // bo nie wiemy z ktorej strony pojedzie gracz
            if (left == 1 || right == 1)                                                        //
                return false;                                                                   //

            left  = ScanItem(sowing[index], toSow - 1,                   -1, -1);               // Nie mozemy dawac itemow w jednym rzedzie
            right = ScanItem(sowing[index], toSow + 1, sowing[index].Length, +1);               //
            if (left == 1 || right == 1)                                                        //
                return false;                                                                   //

            return true;
        }

#if UNITY_EDITOR
        public virtual void Validate(Transform root, Transform toValidate, string path, List<string> paths)
        {
            string directory = System.IO.Path.GetDirectoryName(path);
            IEnumerable<XElement> xElements = GetXElements(directory);
            if (!ValidateInput(xElements, directory))
                return;

            string level       = name.Replace("Planner", "");
            segmentConnections = new List<SegmentConnection>();
            obstacles          = new List<Obstacle>();
            items              = new List<Item>();
            foreach (var xElement in xElements)
            {
                if (xElement.Name.LocalName == "SegmentConnections")
                {
                    foreach (var element in xElement.Elements())
                        segmentConnections.Add(new SegmentConnection($"{level}Segment_{element.Name.LocalName}", JSON.Parse(element.Value).AsStringList.Select(element_1 => $"{level}Segment_{element_1}").ToList()));
                }
                else if (xElement.Name.LocalName == "Obstacles")
                {
                    foreach (var obstacle in xElement.Elements())
                    {
                        float minDifficulty = float.Parse(obstacle.Element("MinDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                        float maxDifficulty = float.Parse(obstacle.Element("MaxDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                        bool left = obstacle.Element("AnchorLeft") != null;
                        bool right = obstacle.Element("AnchorRight") != null;
                        Obstacle.Anchor anchor = Obstacle.Anchor.None;
                        if (left && right)
                            anchor = Obstacle.Anchor.Both;
                        else if (left)
                            anchor = Obstacle.Anchor.Left;
                        else if (right)
                            anchor = Obstacle.Anchor.Right;

                        obstacles.Add(new Obstacle($"{level}Obstacle_{obstacle.Name.LocalName}", minDifficulty, maxDifficulty, anchor, JSON.Parse(obstacle.Element("Matrix").Value).ToString()));
                    }
                }
                else if (xElement.Name.LocalName == "Items")
                {
                    foreach (var item in xElement.Elements())
                    {
                        if (item.Elements().Count() == 1)
                        {
                            items.Add(new Item($"{level}Item_{item.Name.LocalName}"));
                        }
                        else
                        {
                            float minDifficulty = float.Parse(item.Element("MinDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                            float maxDifficulty = float.Parse(item.Element("MaxDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                            items.Add(new Item($"{level}Item_{item.Name.LocalName}", minDifficulty, maxDifficulty));
                        }
                    }
                }
            }

            try
            {
                if (straightWeight <= 0f       ||
                    cornerWeight <= 0f         ||
                    difficultyCurve.length < 2 ||
                    emptyCurve.length < 2)
                {
                    throw new Exception();
                }

                if (emptyWeight <= 0f    ||
                    obstacleWeight <= 0f ||
                    itemWeight_0 <= 0f   ||
                    itemWeight_1 <= 0f   ||
                    itemDistance <= 0f)
                {
                    throw new Exception();
                }
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect LevelPlanner! Exception line: {line}");
            }
        }

        private IEnumerable<XElement> GetXElements(string directory)
        {
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>(directory + "/Input.xml");
            return XDocument.Parse(file.text).Root.Elements();
        }

        private bool ValidateInput(IEnumerable<XElement> xElements, string directory)
        {
            try
            {
                string level = name.Replace("Planner", "");

                List<string> segmentPaths = AssetDatabase.FindAssets("t:prefab", new[] { $"{directory}/Segments" })
                                                         .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                                         .ToList();
                List<string> obstaclePaths = AssetDatabase.FindAssets("t:prefab", new[] { $"{directory}/Obstacles" })
                                                          .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                                          .ToList();
                List<string> itemPaths = AssetDatabase.FindAssets("t:prefab", new[] { $"{directory}/Items" })
                                                      .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                                      .ToList();

                if (!segmentPaths.Exists(element => element.EndsWith($"{level}Segment_Start.prefab")) ||
                    !segmentPaths.Exists(element => element.EndsWith($"{level}Segment_TL.prefab"))    ||
                    !segmentPaths.Exists(element => element.EndsWith($"{level}Segment_TR.prefab")))
                {
                    throw new Exception();
                }
                if (obstaclePaths.Count == 0)
                    throw new Exception();
                if (itemPaths.Count == 0)
                    throw new Exception();

                foreach (var xElement in xElements)
                {
                    if (xElement.Name.LocalName == "SegmentConnections")
                    {
                        Dictionary<string, string[]> connections = new Dictionary<string, string[]>();
                        foreach (var element in xElement.Elements())
                            connections.Add(element.Name.LocalName, JSON.Parse(element.Value).AsStringArray);

                        if (connections.Count != segmentPaths.Count)
                            throw new Exception();
                        foreach (var connection in connections)
                        {
                            if (!segmentPaths.Exists(element => element.EndsWith($"{level}Segment_{connection.Key}.prefab")))
                                throw new Exception();
                        }
                        foreach (var connection in connections)
                        {
                            if (connection.Value.Length == 0                                   ||
                                connection.Value.Length != connection.Value.Distinct().Count() ||
                                connection.Value.Contains("Start")                             ||
                                connection.Value.Any(element => !connections.ContainsKey(element)))
                            {
                                throw new Exception();
                            }
                        }
                        foreach (var connection in connections)
                        {
                            if (BFS(connections, connection.Key).Count != connections.Count - 1)
                                throw new Exception();
                        }
                    }
                    else if (xElement.Name.LocalName == "Obstacles")
                    {
                        List<string> names = xElement.Elements().Select(element => element.Name.LocalName).ToList();
                        if (names.Count == 0                        ||
                            names.Count != names.Distinct().Count() ||
                            names.Exists(name => !obstaclePaths.Exists(path => path.EndsWith($"{level}Obstacle_{name}.prefab"))))
                        {
                            throw new Exception();
                        }

                        foreach (var obstacle in xElement.Elements())
                        {
                            float minDifficulty = float.Parse(obstacle.Element("MinDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                            float maxDifficulty = float.Parse(obstacle.Element("MaxDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                            if (minDifficulty < 0f ||
                                maxDifficulty < 0f ||
                                minDifficulty >= maxDifficulty)
                            {
                                throw new Exception();
                            }

                            if (obstacle.Element("AnchorLeft") != null && !obstacle.Element("AnchorLeft").IsEmpty)
                                throw new Exception();
                            if (obstacle.Element("AnchorRight") != null && !obstacle.Element("AnchorRight").IsEmpty)
                                throw new Exception();

                            JSONArray node = JSON.Parse(obstacle.Element("Matrix").Value).AsArray;
                            if (node.Count == 0 || node[0].AsArray.Count == 0 || !node[0].AsArray[0].IsString)
                                throw new Exception();
                            foreach (var row in node)
                            {
                                if (node[0].AsArray.Count != row.Value.AsArray.Count)
                                    throw new Exception();

                                foreach (var column in row.Value)
                                {
                                    if (column.Value.AsChar != 'f' &&
                                        column.Value.AsChar != 'j' &&
                                        column.Value.AsChar != 'o' &&
                                        column.Value.AsChar != 'p')
                                        throw new Exception();

                                    if (column.Value.AsChar == 'p' && node.Count < 2)
                                        throw new Exception();
                                }
                            }
                        }
                    }
                    else if (xElement.Name.LocalName == "Items")
                    {
                        List<string> names = xElement.Elements().Select(element => element.Name.LocalName).ToList();
                        if (names.Count != itemPaths.Count          ||
                            names.Count != names.Distinct().Count() ||
                            names.Exists(name => !itemPaths.Exists(path => path.EndsWith($"{name}.prefab"))))
                        {
                            throw new Exception();
                        }

                        foreach (var item in xElement.Elements())
                        {
                            if (item.Elements().Count() == 1)
                            {
                                var small = item.Element("Small");
                                if (small == null || !small.IsEmpty)
                                    throw new Exception();
                            }
                            else if (item.Elements().Count() == 2)
                            {
                                float minDifficulty = float.Parse(item.Element("MinDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);
                                float maxDifficulty = float.Parse(item.Element("MaxDifficulty").Value, CultureInfo.InvariantCulture.NumberFormat);

                                if (minDifficulty < 0f ||
                                    maxDifficulty < 0f ||
                                    minDifficulty >= maxDifficulty)
                                {
                                    throw new Exception();
                                }
                            }
                            else
                            {
                                throw new Exception();
                            }
                        }
                    }
                    else
                    {
                        throw new Exception();
                    }
                }
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect input file! Exception line: {line}");

                return false;
            }

            return true;
        }

        // https://eduinf.waw.pl/inf/utils/011_2011/0105.php
        private List<string> BFS(Dictionary<string, string[]> connections, string segment)
        {
            List<string> visited = new List<string>();
            List<string> toVisit = new List<string>();
            bool self = false;

            toVisit.Add(segment);
            while (toVisit.Count > 0)
            {
                string current = toVisit[0];
                toVisit.RemoveAt(0);
                visited.Add(current);

                foreach (var element in connections[current])
                {
                    if (element == segment)
                        self = true;

                    if (visited.Contains(element) || toVisit.Contains(element))
                        continue;

                    toVisit.Add(element);
                }
            }

            if (!self)
                visited.Remove(segment);
            return visited;
        }
#endif
    }
}