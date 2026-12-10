using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uncut.Tests.PlayMode
{
    public class UncutStationInteractionPlayModeTests : InputTestFixture
    {
        const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static Assembly ProductionAssembly => AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(candidate => candidate.GetName().Name == "Assembly-CSharp")
            ?? Assembly.Load("Assembly-CSharp");

        static object GetField(object target, string name)
        {
            var field = target.GetType().GetField(name, InstanceMembers);
            Assert.That(field, Is.Not.Null, $"Expected field '{name}' on {target.GetType().FullName}.");
            return field.GetValue(target);
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstanceMembers);
            Assert.That(field, Is.Not.Null, $"Expected field '{name}' on {target.GetType().FullName}.");
            field.SetValue(target, value);
        }

        static void Tap(VisualElement element)
        {
            var position = element.worldBound.center;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = position }))
            {
                down.target = element;
                element.SendEvent(down);
            }
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = position }))
            {
                up.target = element;
                element.SendEvent(up);
            }
        }

        static object Invoke(object target, string name, params object[] arguments)
        {
            var method = target.GetType().GetMethod(name, InstanceMembers);
            Assert.That(method, Is.Not.Null, $"Expected method '{name}' on {target.GetType().FullName}.");
            return method.Invoke(target, arguments);
        }

        static GameObject FindStationObject(string stationName)
        {
            var stationType = ProductionAssembly.GetType("Uncut.UncutInteractable", true);
            var stationProperty = stationType.GetProperty("Station", InstanceMembers);
            var expectedStation = Enum.Parse(stationProperty.PropertyType, stationName);
            var interactables = Resources.FindObjectsOfTypeAll(stationType);

            foreach (var interactable in interactables)
            {
                var gameObject = ((Component)interactable).gameObject;
                if (!gameObject.activeInHierarchy || !gameObject.scene.IsValid() ||
                    !Equals(stationProperty.GetValue(interactable), expectedStation))
                    continue;

                var collider = gameObject.GetComponentInChildren<Collider>();
                if (collider != null && !collider.isTrigger)
                    return collider.gameObject;
            }

            Assert.Fail($"Could not find active Scene1 interactable '{stationName}'.");
            return null;
        }

        static object FindInteractable(GameObject colliderObject)
        {
            var type = ProductionAssembly.GetType("Uncut.UncutInteractable", true);
            return colliderObject.GetComponentInParent(type);
        }

        static IEnumerator WaitForCamera()
        {
            yield return new WaitForSecondsRealtime(1.2f);
        }

        IEnumerator ClickObject(Mouse mouse, GameObject colliderObject, Component interactionSystem)
        {
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null, "Scene1 must provide the interaction camera.");
            var collider = colliderObject.GetComponent<Collider>();
            var bounds = collider.bounds;
            // The publication desk is now a separate physical area; approach it before testing pointer interaction.
            if (colliderObject.name.Contains("Typewriter")) camera.transform.SetPositionAndRotation(new Vector3(1.15f,1.65f,3.55f), Quaternion.LookRotation(bounds.center-new Vector3(1.15f,1.65f,3.55f)));
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3[] corners =
            {
                new Vector3(min.x, min.y, min.z), new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z)
            };
            var projected = corners.Select(camera.WorldToScreenPoint).Where(point => point.z > 0).ToArray();
            Assert.That(projected.Length, Is.GreaterThan(0), "The station must be in front of the gameplay camera.");
            float left = Mathf.Max(0, projected.Min(point => point.x));
            float right = Mathf.Min(Screen.width, projected.Max(point => point.x));
            float bottom = Mathf.Max(0, projected.Min(point => point.y));
            float top = Mathf.Min(Screen.height, projected.Max(point => point.y));
            var station = FindInteractable(colliderObject);
            Vector2? clickPoint = null;
            var stationType = station.GetType();
            var root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            var blockers = new HashSet<string>();
            // Act cards and notifications can temporarily cover a station.
            float waitUntil = Time.realtimeSinceStartup + 8f;
            do
            {
                blockers.Clear();
                for (int y = 0; y < 5 && clickPoint == null; y++)
                for (int x = 0; x < 5 && clickPoint == null; x++)
                {
                    var sample = new Vector2(Mathf.Lerp(left, right, (x + 0.5f) / 5f), Mathf.Lerp(bottom, top, (y + 0.5f) / 5f));
                    var ray = camera.ScreenPointToRay(sample);
                    if (!Physics.Raycast(ray, out var hit, 25f, 1 << 8, QueryTriggerInteraction.Ignore) ||
                        !Equals(hit.collider.GetComponentInParent(stationType), station))
                        continue;

                    if (!(bool)Invoke(interactionSystem, "IsPointerOverInteractiveUi", sample))
                    {
                        clickPoint = sample;
                        break;
                    }

                    var position = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sample.x, Screen.height - sample.y));
                    var chain = new List<string>();
                    for (var element = root.panel.Pick(position); element != null; element = element.parent)
                        chain.Add(element.name + "." + string.Join(".", element.GetClasses()));
                    blockers.Add(string.Join(" > ", chain));
                }
                if (!clickPoint.HasValue) yield return new WaitForSecondsRealtime(0.1f);
            }
            while (!clickPoint.HasValue && Time.realtimeSinceStartup < waitUntil);

            Assert.That(clickPoint.HasValue, Is.True,
                $"No unobstructed screen point on {colliderObject.name}. UI paths: {string.Join(" | ", blockers)}");
            Set(mouse.position, clickPoint.Value);
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Assert.That(mouse.leftButton.wasPressedThisFrame, Is.True, "The injected mouse press must reach the Input System.");
            Release(mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MouseClicksOpenStationsAtTheirUnlockedPhases()
        {
            var load = SceneManager.LoadSceneAsync("Scene1", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "Scene1 must be included in the build settings.");
            while (!load.isDone)
                yield return null;
            yield return null;

            var gameType = ProductionAssembly.GetType("Uncut.UncutGame", true);
            var gameObject = UnityEngine.Object.FindObjectsByType(gameType, FindObjectsSortMode.None)
                .Cast<Component>()
                .Select(component => component.gameObject)
                .FirstOrDefault();
            Assert.That(gameObject, Is.Not.Null, "Scene1 must contain the UncutGame coordinator.");
            var fpsType = ProductionAssembly.GetType("Uncut.UncutFirstPerson", true);
            var fps = Camera.main.GetComponent(fpsType) as Behaviour;
            fps.enabled = false; UnityEngine.Cursor.lockState = CursorLockMode.None;
            var game = gameObject.GetComponent(gameType);
            Invoke(game, "StartGame"); Invoke(game, "StartGame"); Invoke(game, "StartGame");
            var hud = gameObject.GetComponent<UIDocument>().rootVisualElement.Q("hud");
            var firstPip = hud.Q("action-pips")[0];
            Assert.That(hud.Q(className: "next"), Is.Not.Null, "The active checklist row must be highlighted.");

            var mouse = InputSystem.AddDevice<Mouse>();
            var interactionSystemType = ProductionAssembly.GetType("Uncut.UncutInteractionSystem", true);
            var interactionSystem = UnityEngine.Object.FindObjectsByType(interactionSystemType, FindObjectsSortMode.None)
                .Cast<Component>()
                .FirstOrDefault();
            Assert.That(interactionSystem, Is.Not.Null, "Scene1 must contain the 3D interaction system.");
            yield return new WaitForSecondsRealtime(5.5f);

            var monitor = FindStationObject("Monitor");
            yield return ClickObject(mouse, monitor, interactionSystem);
            Assert.That(GetField(game, "tab"), Is.EqualTo("video"));
            Assert.That(GetField(game, "atStation"), Is.True, "The monitor click must open video investigation.");
            Assert.That(gameObject.GetComponent<UIDocument>().rootVisualElement
                .Query(className: "station-video").First(), Is.Not.Null);
            Invoke(game, "GoDesk");
            yield return WaitForCamera();

            var laptop = FindStationObject("Laptop");
            yield return ClickObject(mouse, laptop, interactionSystem);
            Assert.That(GetField(game, "atStation"), Is.False, "Research must stay locked during Act 1.");
            Assert.That(GetField(game, "tab"), Is.EqualTo("video"));
            Invoke(game, "SetTab", "video");
            Invoke(game, "SeekVideo", 2f);
            // Supply a selection inside the visible envelope, then use the real clue validator.
            SetField(game, "markRect", (Rect?)new Rect(.4f, .45f, .16f, .2f));
            Invoke(game, "MarkVideoMoment");
            Assert.That(gameType.GetProperty("act", InstanceMembers).GetValue(game), Is.EqualTo(2));
            Invoke(game, "GoDesk");
            yield return new WaitForSecondsRealtime(5f);

            var actTwoStations = new[] { ("Laptop", "research"), ("InvestigationBoard", "board"), ("Timeline", "timeline") };
            foreach (var (stationName, expectedTab) in actTwoStations)
            {
                yield return ClickObject(mouse, FindStationObject(stationName), interactionSystem);
                Assert.That(GetField(game, "atStation"), Is.True, $"{stationName} must open in Act 2.");
                Assert.That(GetField(game, "tab"), Is.EqualTo(expectedTab));
                Invoke(game, "GoDesk");
                yield return WaitForCamera();
            }

            yield return ClickObject(mouse, FindStationObject("Smartphone"), interactionSystem);
            Assert.That(GetField(game, "phoneOpen"), Is.True, "The smartphone must open through its 3D object.");
            var panel = gameObject.GetComponent<UIDocument>().rootVisualElement.Q("phone-panel");
            Assert.That(panel.Contains(gameObject.GetComponent<UIDocument>().rootVisualElement.Q("kim-chat-input")), Is.True);
            Assert.That(panel.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible));
            Invoke(game, "SetPhoneOpen", false, true);
            yield return null;
            Assert.That(panel.resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden));

            Invoke(game, "SetTab", "research");
            Invoke(game, "StartResearch", "tally");
            Invoke(game, "CloseDialog");
            Assert.That(hud.Q("action-pips")[0], Is.SameAs(firstPip));
            Assert.That(hud.Q("action-pips").Query(className: "full").ToList().Count, Is.EqualTo(2));
            Invoke(game, "StartResearch", "audio");
            Invoke(game, "CloseDialog");
            Invoke(game, "StartResearch", "archive");
            var root = gameObject.GetComponent<UIDocument>().rootVisualElement;
            yield return null;
            Tap(root.Query<Label>(className: "rs-pick").ToList()[1]);
            yield return null;
            Tap(root.Query<Label>().ToList().First(label => label.text == "Ergebnis übernehmen →"));
            yield return new WaitForSecondsRealtime(5f);
            Invoke(game, "CloseDialog");
            Assert.That(gameType.GetProperty("act", InstanceMembers).GetValue(game), Is.EqualTo(3));
            Invoke(game, "GoDesk");
            yield return WaitForCamera();
            yield return ClickObject(mouse, FindStationObject("Typewriter"), interactionSystem);
            Assert.That(GetField(game, "atStation"), Is.True, "The typewriter must open report writing in Act 3.");
            Assert.That(GetField(game, "tab"), Is.EqualTo("publish"));
            Assert.That(gameObject.GetComponent<UIDocument>().rootVisualElement
                .Query(className: "station-publish").First(), Is.Not.Null);

            var progress = hud.Q<Label>(className: "sticky-progress");
            Assert.That(progress.text, Does.StartWith("0/3"));
            Invoke(game, "ToggleClaim", "take");
            Assert.That(progress.text, Does.StartWith("1/3"), "Selecting a claim must advance the HUD immediately.");
            SetField(game, "proofPicker", "take");
            Invoke(game, "PickProof", "viral");
            Assert.That(progress.text, Does.StartWith("2/3"), "Attaching proof must advance the HUD immediately.");
            Invoke(game, "ToggleClaim", "take");
            Assert.That(progress.text, Does.StartWith("0/3"), "Removing the claim must update the objective again.");

            Invoke(game, "LoadCase", "c2");
            Assert.That(GetField(game, "currentScreen"), Is.EqualTo("intro"));
            Assert.That(gameType.GetProperty("act", InstanceMembers).GetValue(game), Is.EqualTo(1));
            Invoke(game, "StartGame"); Invoke(game, "StartGame"); Invoke(game, "StartGame");
            Invoke(game, "SpendTime", 48);
            Assert.That(gameType.GetProperty("act", InstanceMembers).GetValue(game), Is.EqualTo(3));
            Assert.That(GetField(game, "tab"), Is.EqualTo("publish"));
            Assert.That(root.Query(className: "station-publish").First(), Is.Not.Null);
        }
    }
}





