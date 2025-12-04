using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using System.IO;

namespace TextProcessingLab
{
    public class Word
    {
        public string Value { get; set; }
        public Word(string value) { Value = value; }
        public override string ToString() => Value;
    }

    public class Punctuation
    {
        public string Value { get; set; }
        public Punctuation(string value) { Value = value; }
        public override string ToString() => Value;
    }

    public class Sentence
    {
        public List<object> Tokens { get; set; } = new List<object>();

        public void AddToken(object token) => Tokens.Add(token);

        public List<Word> GetWords() =>
            Tokens.OfType<Word>().ToList();

        public int WordCount => GetWords().Count;

        public int Length => Tokens.Sum(t => t.ToString().Length);

        public bool IsInterrogative =>
            Tokens.LastOrDefault() is Punctuation p && p.Value == "?";

        public override string ToString() =>
            string.Join(" ", Tokens.Select(t => t.ToString()));
    }

    public class Text
    {
        public List<Sentence> Sentences { get; set; } = new List<Sentence>();

        public void AddSentence(Sentence s) => Sentences.Add(s);

        public void PrintSentencesByWordCount()
        {
            foreach (var s in Sentences.OrderBy(x => x.WordCount))
                Console.WriteLine(s);
        }

        public void PrintSentencesByLength()
        {
            foreach (var s in Sentences.OrderBy(x => x.Length))
                Console.WriteLine(s);
        }

        public void PrintWordsInQuestions(int length)
        {
            var words = new HashSet<string>();
            foreach (var s in Sentences.Where(x => x.IsInterrogative))
            {
                foreach (var w in s.GetWords().Where(w => w.Value.Length == length))
                    words.Add(w.Value.ToLower());
            }
            Console.WriteLine(string.Join(", ", words));
        }

        public void RemoveWords(int length)
        {
            string vowels = "aeiouаеёиоуыэюя";
            foreach (var s in Sentences)
            {
                s.Tokens = s.Tokens.Where(t =>
                {
                    if (t is Word w)
                    {
                        return !(w.Value.Length == length &&
                                 !vowels.Contains(char.ToLower(w.Value[0])));
                    }
                    return true;
                }).ToList();
            }
        }

        public void ReplaceWordsInSentence(int sentenceIndex, int length, string replacement)
        {
            if (sentenceIndex < 0 || sentenceIndex >= Sentences.Count) return;
            var s = Sentences[sentenceIndex];
            for (int i = 0; i < s.Tokens.Count; i++)
            {
                if (s.Tokens[i] is Word w && w.Value.Length == length)
                    s.Tokens[i] = new Word(replacement);
            }
        }

        public void RemoveStopWords(HashSet<string> stopwords)
        {
            foreach (var s in Sentences)
            {
                s.Tokens = s.Tokens.Where(t =>
                {
                    if (t is Word w)
                        return !stopwords.Contains(w.Value.ToLower());
                    return true;
                }).ToList();
            }
        }

        public void ExportToXml(string filename)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(Text));
            using (var fs = new FileStream(filename, FileMode.Create))
            {
                serializer.Serialize(fs, this);
            }
        }

        public void BuildConcordance()
        {
            var dict = new SortedDictionary<string, (int count, HashSet<int> lines)>();
            for (int i = 0; i < Sentences.Count; i++)
            {
                foreach (var w in Sentences[i].GetWords())
                {
                    string key = w.Value.ToLower();
                    if (!dict.ContainsKey(key))
                        dict[key] = (0, new HashSet<int>());
                    var entry = dict[key];
                    entry.count++;
                    entry.lines.Add(i + 1);
                    dict[key] = entry;
                }
            }

            foreach (var kv in dict)
            {
                Console.WriteLine($"{kv.Key} {kv.Value.count}: {string.Join(" ", kv.Value.lines)}");
            }
        }
    }

    public class SimpleParser
    {
        public static Text Parse(string input)
        {
            Text text = new Text();
            string[] sentences = Regex.Split(input, @"(?<=[.!?])\s+");

            foreach (var s in sentences)
            {
                if (string.IsNullOrWhiteSpace(s)) continue;
                Sentence sentence = new Sentence();

                var tokens = Regex.Split(s, @"(\W)");
                foreach (var t in tokens)
                {
                    if (string.IsNullOrWhiteSpace(t)) continue;
                    if (Regex.IsMatch(t, @"^\w+$"))
                        sentence.AddToken(new Word(t));
                    else
                        sentence.AddToken(new Punctuation(t));
                }
                text.AddSentence(sentence);
            }
            return text;
        }
    }

    class Program
    {
        static void Main()
        {
            string input = "Is this the final version of the report? I thought we had already submitted it. Let's finalize everything today!";
            Text text = SimpleParser.Parse(input);

            Console.WriteLine("Сортировка по количеству слов:");
            text.PrintSentencesByWordCount();

            Console.WriteLine("\n Сортировка по длине:");
            text.PrintSentencesByLength();

            Console.WriteLine("\n Слова длиной 2 в вопросительных предложениях:");
            text.PrintWordsInQuestions(2);

            Console.WriteLine("\nУдаление слов длиной 3, начинающихся с согласной:");
            text.RemoveWords(3);
            foreach (var s in text.Sentences) Console.WriteLine(s);

            Console.WriteLine("\nЗамена слов длиной 4 в первом предложении:");
            text.ReplaceWordsInSentence(0, 4, "XXXX");
            Console.WriteLine(text.Sentences[0]);

            Console.WriteLine("\n Конкорданс:");
            text.BuildConcordance();

            text.ExportToXml("output.xml");
        }
    }
}
