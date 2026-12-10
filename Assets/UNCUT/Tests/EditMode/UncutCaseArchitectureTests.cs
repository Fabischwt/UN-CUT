using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Uncut.Tests
{
    public class UncutCaseArchitectureTests
    {
        const BindingFlags Methods = BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags Properties = BindingFlags.Instance | BindingFlags.NonPublic;
        static Assembly GameAssembly => Assembly.Load("Assembly-CSharp");

        static object Call(string type, string method, params object[] args) =>
            GameAssembly.GetType("Uncut." + type, true).GetMethod(method, Methods).Invoke(null, args);

        static string ReadTemplate() =>
            File.ReadAllText(Path.Combine(Application.dataPath, "../Docs/Examples/CaseTemplate.json"));

        static object ReadCase(string json)
        {
            object[] args = { json, null, null };
            Assert.That(Call("UncutCaseFile", "TryRead", args), Is.EqualTo(true), args[2] as string);
            Assert.That(args[1], Is.Not.Null);
            return args[1];
        }

        static object State() => Activator.CreateInstance(GameAssembly.GetType("Uncut.UncutGameState", true), true);

        static object Field(object target, string name) => target.GetType().GetField(name).GetValue(target);

        static object Property(object target, string name) => target.GetType().GetProperty(name, Properties).GetValue(target);

        static void SetProperty(object target, string name, object value) =>
            target.GetType().GetProperty(name, Properties).SetValue(target, value);

        [Test]
        public void SerializedCaseUsesTheSameClueResearchConnectionAndProgressionRules()
        {
            var data = ReadCase(ReadTemplate());
            var conditions = Field(data, "progression");
            var state = State();
            state.GetType().GetMethod("Reset", Properties).Invoke(state, new[] { Field(conditions, "researchActions") });
            SetProperty(state, "VideoTime", 2f);
            Assert.That(Call("UncutProgression", "StationUnlocked", state, "research"), Is.False);
            Assert.That(Call("UncutVideoInvestigation", "Inspect", data, state, new Rect(.4f, .45f, .16f, .2f), null)
                .ToString(), Is.EqualTo("Recorded"));
            Assert.That(Property(state, "Evidence"), Does.Contain("observation"));
            Assert.That(Call("UncutProgression", "AutomaticAct", state), Is.EqualTo(2));
            Assert.That(Call("UncutProgression", "TryAdvanceAct", state, 2), Is.True);
            Assert.That(Call("UncutProgression", "StationUnlocked", state, "research"), Is.True);

            Call("UncutResearch", "Complete", data, state, "archive");
            Call("UncutResearch", "Complete", data, state, "archive");
            Assert.That(Property(state, "Actions"), Is.EqualTo(1));
            Assert.That(Property(state, "Evidence"), Does.Contain("archive"));
            Assert.That(Call("UncutProgression", "ReadyForReport", state, conditions), Is.False);
            Assert.That(Call("UncutEvidenceRules", "Connect", data, state, "viral", "archive").ToString(), Is.EqualTo("Supported"));
            Assert.That(Call("UncutProgression", "ReadyForReport", state, conditions), Is.True);
            Assert.That(Call("UncutProgression", "StationUnlocked", state, "publish"), Is.False);
            Assert.That(Call("UncutProgression", "TryAdvanceAct", state, 3), Is.True);
            ((IDictionary)Property(state, "Report")).Add("context", "archive");
            Assert.That(Call("UncutReportEvaluator", "TryPublish", data, state, "report", null), Is.True);
            Assert.That(Property(state, "Ending"), Is.EqualTo("evidence"));
        }

        [Test]
        public void SerializedCaseRejectsUnknownEvidence()
        {
            const string valid = "\"evidence\": \"observation\"";
            string json = ReadTemplate();
            Assert.That(json, Does.Contain(valid));
            object[] args = { json.Replace(valid, "\"evidence\": \"missing\""), null, null };
            Assert.That(Call("UncutCaseFile", "TryRead", args), Is.EqualTo(false));
            Assert.That(args[2], Does.Contain("Unknown evidence in clue"));
        }

        [Test]
        public void SerializedCaseRejectsAccusationFlagOnTrueClaim()
        {
            string json = ReadTemplate().Replace("\"truth\": \"true\"", "\"truth\": \"true\", \"triggersAccusation\": true");
            object[] args = { json, null, null };
            Assert.That(Call("UncutCaseFile", "TryRead", args), Is.False);
            Assert.That(args[2], Does.Contain("accusation"));
        }

        [Test]
        public void ReplacingTimelineEntryPreservesCardsBeyondAGap()
        {
            var data = ReadCase(ReadTemplate());
            var state = State();
            var evidence = (IList)Property(state, "Evidence");
            evidence.Add("archive");
            evidence.Add("note");
            Assert.That(Call("UncutTimelineRules", "Place", data, state, "clip", 0), Is.True);
            Assert.That(Call("UncutTimelineRules", "Place", data, state, "note", 2), Is.True);
            Assert.That(Call("UncutTimelineRules", "Place", data, state, "archive", 0), Is.True);
            var timeline = (IDictionary)Property(state, "Timeline");
            Assert.That(timeline[0], Is.EqualTo("archive"));
            Assert.That(timeline[1], Is.EqualTo("clip"));
            Assert.That(timeline[2], Is.EqualTo("note"));
            Assert.That(Call("UncutTimelineRules", "Check", data, state).ToString(), Is.EqualTo("Incorrect"));
            Assert.That(Call("UncutTimelineRules", "Place", data, state, "clip", 0), Is.True);
            Assert.That(Call("UncutTimelineRules", "Check", data, state).ToString(), Is.EqualTo("Correct"));
            Call("UncutTimelineRules", "Clear", state);
            Assert.That(timeline.Count, Is.Zero);
            Assert.That(Property(state, "TimelineCorrect"), Is.False);
        }
    }
}
