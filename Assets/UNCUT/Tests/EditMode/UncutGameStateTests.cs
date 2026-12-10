using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Uncut.Tests
{
    public class UncutGameStateTests
    {
        static readonly BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static Assembly ProductionAssembly
        {
            get
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(candidate => candidate.GetName().Name == "Assembly-CSharp");
                return assembly ?? Assembly.Load("Assembly-CSharp");
            }
        }

        static object NewState()
        {
            var stateType = ProductionAssembly.GetType("Uncut.UncutGameState", true);
            return Activator.CreateInstance(stateType, true);
        }

        static object Read(object target, string name)
        {
            var property = target.GetType().GetProperty(name, InstanceMembers);
            Assert.That(property, Is.Not.Null, $"Expected state property '{name}'.");
            return property.GetValue(target);
        }

        static void Set(object target, string name, object value)
        {
            var property = target.GetType().GetProperty(name, InstanceMembers);
            Assert.That(property, Is.Not.Null, $"Expected state property '{name}'.");
            property.GetSetMethod(true).Invoke(target, new[] { value });
        }

        static void Reset(object state)
        {
            var reset = state.GetType().GetMethod("Reset", InstanceMembers);
            Assert.That(reset, Is.Not.Null, "Expected the state reset operation.");
            reset.Invoke(state, new object[] { 3 });
        }

        static int Count(object collection)
        {
            var count = collection.GetType().GetProperty("Count", InstanceMembers);
            return Convert.ToInt32(count.GetValue(collection));
        }

        [Test]
        public void NewStateStartsAtTheDeterministicSessionDefaults()
        {
            var state = NewState();

            Assert.That(Read(state, "Actions"), Is.EqualTo(3));
            CollectionAssert.AreEqual(new[] { "viral" }, (IEnumerable)Read(state, "Evidence"));
            Assert.That(Count(Read(state, "Researched")), Is.Zero);
            Assert.That(Count(Read(state, "Connections")), Is.Zero);
            Assert.That(Read(state, "Minutes"), Is.Zero);
            Assert.That(Read(state, "Deadline"), Is.False);
            Assert.That(Read(state, "Harmed"), Is.False);
            Assert.That(Count(Read(state, "Report")), Is.Zero);
            Assert.That(Count(Read(state, "Timeline")), Is.Zero);
            Assert.That(Read(state, "Rumor"), Is.EqualTo(1));
            Assert.That(Read(state, "Published"), Is.False);
            Assert.That(Read(state, "VideoVersion"), Is.EqualTo("viral"));
            Assert.That(Read(state, "VideoTime"), Is.Zero);
            Assert.That(Read(state, "Act"), Is.EqualTo(1));
        }

        [Test]
        public void ResetClearsProgressAndRestoresInitialValues()
        {
            var state = NewState();
            var oldEvidence = Read(state, "Evidence");
            ((IList)oldEvidence).Add("archive");
            ((IList)Read(state, "Researched")).Add("archive");
            ((IList)Read(state, "Connections")).Add(new[] { "viral", "memo" });
            ((IDictionary)Read(state, "Report"))["theft"] = "viral";
            ((IDictionary)Read(state, "Timeline"))[0] = "take";
            ((IList)Read(state, "Feed")).Add(null);
            ((IList)Read(state, "VideoClues")).Add(null);
            Set(state, "KimFlags", new HashSet<string> { "intro" });
            Set(state, "Actions", 0);
            Set(state, "WrongStreak", 2);
            Set(state, "BoardStreak", 3);
            Set(state, "Minutes", 48);
            Set(state, "Deadline", true);
            Set(state, "Harmed", true);
            var result = Activator.CreateInstance(ProductionAssembly.GetType("Uncut.ReportResult", true), true);
            result.GetType().GetField("type").SetValue(result, "claim");
            Set(state, "Result", result);
            Assert.That(Read(state, "Published"), Is.True);
            Assert.That(Read(state, "Ending"), Is.EqualTo("claim"));
            Set(state, "TimelineCorrect", true);
            Set(state, "Rumor", 6);
            Set(state, "VideoVersion", "full");
            Set(state, "VideoTime", 12f);
            Set(state, "Act", 3);
            Set(state, "KimErrorSaid", true);
            Set(state, "KimErrorCorrected", true);

            Reset(state);

            Assert.That(Read(state, "Actions"), Is.EqualTo(3));
            CollectionAssert.AreEqual(new[] { "viral" }, (IEnumerable)Read(state, "Evidence"));
            Assert.That(Read(state, "Evidence"), Is.Not.SameAs(oldEvidence));
            Assert.That(Count(Read(state, "Researched")), Is.Zero);
            Assert.That(Count(Read(state, "Connections")), Is.Zero);
            Assert.That(Count(Read(state, "KimFlags")), Is.Zero);
            Assert.That(Read(state, "WrongStreak"), Is.Zero);
            Assert.That(Read(state, "BoardStreak"), Is.Zero);
            Assert.That(Read(state, "Minutes"), Is.Zero);
            Assert.That(Read(state, "Deadline"), Is.False);
            Assert.That(Read(state, "Harmed"), Is.False);
            Assert.That(Count(Read(state, "Report")), Is.Zero);
            Assert.That(Read(state, "Result"), Is.Null);
            Assert.That(Count(Read(state, "Timeline")), Is.Zero);
            Assert.That(Read(state, "TimelineCorrect"), Is.False);
            Assert.That(Read(state, "Rumor"), Is.EqualTo(1));
            Assert.That(Count(Read(state, "Feed")), Is.Zero);
            Assert.That(Read(state, "Ending"), Is.Null);
            Assert.That(Read(state, "Published"), Is.False);
            Assert.That(Read(state, "VideoVersion"), Is.EqualTo("viral"));
            Assert.That(Read(state, "VideoTime"), Is.Zero);
            Assert.That(Count(Read(state, "VideoClues")), Is.Zero);
            Assert.That(Read(state, "Act"), Is.EqualTo(1));
            Assert.That(Read(state, "KimErrorSaid"), Is.False);
            Assert.That(Read(state, "KimErrorCorrected"), Is.False);

            var historyMethod = ProductionAssembly.GetType("Uncut.KimDialogueContext", true)
                .GetMethod("BuildConversationHistory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(historyMethod.Invoke(null, new[] { Read(state, "Feed") }), Is.EqualTo(string.Empty));
        }
    }
}
