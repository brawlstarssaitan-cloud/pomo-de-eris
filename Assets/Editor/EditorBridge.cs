// Ponte local de automacao do Editor do Unity.
// Escuta apenas em http://127.0.0.1:17890/ (nao acessivel de fora do computador).
// Para desativar, basta apagar este arquivo.
#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class EditorBridge
{
    static HttpListener listener;
    static Thread thread;
    static readonly ConcurrentQueue<HttpListenerContext> queue = new ConcurrentQueue<HttpListenerContext>();
    static readonly List<string> logs = new List<string>();
    static readonly object logLock = new object();
    static readonly List<string> compileErrors = new List<string>();
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static EditorBridge()
    {
        StartServer();
        EditorApplication.update += Pump;
        AssemblyReloadEvents.beforeAssemblyReload += StopServer;
        EditorApplication.quitting += StopServer;
        Application.logMessageReceivedThreaded += OnLog;
        // So durante o Play no editor: o jogo continua rodando com a janela do Unity em segundo plano
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode) Application.runInBackground = true; };
        if (EditorApplication.isPlaying) Application.runInBackground = true;
        CompilationPipeline.compilationStarted += _ => { lock (logLock) compileErrors.Clear(); };
        CompilationPipeline.assemblyCompilationFinished += (asm, msgs) =>
        {
            lock (logLock)
                foreach (var m in msgs)
                    if (m.type == CompilerMessageType.Error) compileErrors.Add(m.message);
        };
    }

    // ---------------- servidor ----------------
    // Tenta a porta 17890 e, se estiver presa (acontece logo depois de recarregar os scripts),
    // as seguintes. A porta usada fica anotada em Temp/EditorBridge.port.
    static double proximaTentativa;
    static bool avisou;

    static void StartServer()
    {
        for (int porta = 17890; porta <= 17895; porta++)
        {
            try
            {
                var l = new HttpListener();
                l.Prefixes.Add("http://127.0.0.1:" + porta + "/");
                l.Start();
                listener = l;
                thread = new Thread(Loop) { IsBackground = true, Name = "EditorBridge" };
                thread.Start();
                try { File.WriteAllText("Temp/EditorBridge.port", porta.ToString()); } catch { }
                avisou = false;
                return;
            }
            catch (Exception e)
            {
                listener = null;
                if (porta == 17895 && !avisou) { avisou = true; Debug.LogWarning("[EditorBridge] nao iniciou (tentando de novo): " + e.Message); }
            }
        }
    }

    static void StopServer()
    {
        try { listener?.Stop(); listener?.Close(); } catch { }
        listener = null;
    }

    static void Loop()
    {
        var l = listener;
        while (l != null && l.IsListening)
        {
            try { queue.Enqueue(l.GetContext()); }
            catch { break; }
        }
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        lock (logLock)
        {
            string line = "[" + type + "] " + msg;
            if (type == LogType.Error || type == LogType.Exception)
                line += "\n    " + string.Join("\n    ", (stack ?? "").Split('\n').Take(4));
            logs.Add(line);
            if (logs.Count > 500) logs.RemoveAt(0);
        }
    }

    static void Pump()
    {
        if (listener == null && EditorApplication.timeSinceStartup > proximaTentativa)
        {
            proximaTentativa = EditorApplication.timeSinceStartup + 2.0;
            StartServer();
        }
        int n = 0;
        while (n++ < 20 && queue.TryDequeue(out var ctx)) Handle(ctx);
    }

    static void Handle(HttpListenerContext ctx)
    {
        string result; int status = 200;
        try
        {
            var q = ctx.Request.QueryString;
            string body = "";
            if (ctx.Request.HasEntityBody)
                using (var r = new StreamReader(ctx.Request.InputStream, Encoding.UTF8)) body = r.ReadToEnd();
            result = Dispatch(ctx.Request.Url.AbsolutePath.Trim('/').ToLowerInvariant(), q, body);
        }
        catch (Exception e) { status = 400; result = "ERRO: " + (e.InnerException ?? e).Message; }
        try
        {
            var bytes = Encoding.UTF8.GetBytes(result ?? "");
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "text/plain; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }
        catch { }
    }

    // ---------------- comandos ----------------
    static string Dispatch(string cmd, NameValueCollection q, string body)
    {
        switch (cmd)
        {
            case "":
            case "help": return Help;
            case "ping":
            case "state": return State();
            case "play": EditorApplication.isPlaying = true; return "entrando no Play Mode";
            case "stop": EditorApplication.isPlaying = false; return "saindo do Play Mode";
            case "pause": EditorApplication.isPaused = !EditorApplication.isPaused; return "pausado=" + EditorApplication.isPaused;
            case "scenes": return Scenes();
            case "open": return OpenScene(q);
            case "save": NotPlaying(); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets(); return "cenas e assets salvos";
            case "hierarchy": return Hierarchy(q);
            case "find": return string.Join("\n", AllObjects().Where(g => g.name.IndexOf(Req(q, "name"), StringComparison.OrdinalIgnoreCase) >= 0).Select(PathOf));
            case "inspect": return Inspect(q);
            case "set": return SetProp(q);
            case "create": return Create(q);
            case "transform": return SetTransform(q);
            case "addcomponent": return AddComp(q);
            case "removecomponent": { var c = Comp(Go(q), Req(q, "type")); Destroy(c); return "componente removido"; }
            case "delete": { var g = Go(q); string p = PathOf(g); Destroy(g); return "apagado: " + p; }
            case "rename": { var g = Go(q); Undo.RecordObject(g, "Rename"); g.name = Req(q, "name"); Dirty(g); return PathOf(g); }
            case "setactive": { var g = Go(q); Undo.RecordObject(g, "SetActive"); g.SetActive(Bool(Req(q, "value"))); Dirty(g); return PathOf(g) + " ativo=" + g.activeSelf; }
            case "parent": return Parent(q);
            case "duplicate": return Duplicate(q);
            case "select": { var g = Go(q); Selection.activeGameObject = g; EditorGUIUtility.PingObject(g); return "selecionado " + PathOf(g); }
            case "menu": return EditorApplication.ExecuteMenuItem(Req(q, "path")) ? "menu executado" : "ERRO: menu nao encontrado";
            case "invoke": return Invoke(q);
            case "refresh": AssetDatabase.Refresh(); return "AssetDatabase.Refresh() feito; compilando=" + EditorApplication.isCompiling;
            case "compile": lock (logLock) return "compilando=" + EditorApplication.isCompiling + "\nerros (" + compileErrors.Count + "):\n" + string.Join("\n", compileErrors);
            case "logs": return Logs(q);
            case "screenshot": return Screenshot(q);
            default: throw new Exception("comando desconhecido: " + cmd + "\n" + Help);
        }
    }

    const string Help =
@"EditorBridge - comandos (GET/POST, parametros na query string):
state | play | stop | pause | scenes | open?path=&save=1|discard=1 | save
hierarchy?depth=&components=1&root= | find?name=
inspect?go=[&component=&depth=] | set?go=&component=&prop=&value=
create?type=Empty|Cube|Sphere|Capsule|Cylinder|Plane|Quad&prefab=Assets/..&name=&parent=&pos=x,y,z&rot=&scale=
transform?go=&pos=&rot=&scale=&local=1 | addcomponent?go=&type= | removecomponent?go=&type=
delete?go= | rename?go=&name= | setactive?go=&value= | parent?go=&parent= | duplicate?go=&name=
select?go= | menu?path= | invoke?type=Classe&method=Metodo[&go=&arg=]
refresh | compile | logs?n=&clear=1 | screenshot?path=&view=game|scene|camera&w=&h=";

    static string State()
    {
        var s = SceneManager.GetActiveScene();
        return "Unity " + Application.unityVersion + "\nprojeto=" + Application.productName +
               "\ncena=" + s.path + " (alterada=" + s.isDirty + ")" +
               "\nplaying=" + EditorApplication.isPlaying + " paused=" + EditorApplication.isPaused +
               " compilando=" + EditorApplication.isCompiling;
    }

    static string Scenes()
    {
        var sb = new StringBuilder("Build Settings:\n");
        foreach (var s in EditorBuildSettings.scenes) sb.AppendLine((s.enabled ? "  [x] " : "  [ ] ") + s.path);
        sb.AppendLine("Todas as cenas no projeto:");
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            sb.AppendLine("  " + AssetDatabase.GUIDToAssetPath(guid));
        return sb.ToString();
    }

    static string OpenScene(NameValueCollection q)
    {
        NotPlaying();
        string path = Req(q, "path");
        var cur = SceneManager.GetActiveScene();
        if (cur.isDirty)
        {
            if (q["save"] == "1") EditorSceneManager.SaveOpenScenes();
            else if (q["discard"] != "1") throw new Exception("a cena atual tem alteracoes nao salvas; use save=1 ou discard=1");
        }
        var mode = q["additive"] == "1" ? OpenSceneMode.Additive : OpenSceneMode.Single;
        var sc = EditorSceneManager.OpenScene(path, mode);
        return "aberta: " + sc.path;
    }

    static string Hierarchy(NameValueCollection q)
    {
        int depth = q["depth"] != null ? int.Parse(q["depth"]) : 50;
        bool comps = q["components"] == "1";
        var sb = new StringBuilder();
        IEnumerable<Transform> roots;
        if (q["root"] != null) roots = new[] { Go(q, "root").transform };
        else
        {
            var list = new List<Transform>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                sb.AppendLine("# " + s.path);
                list.AddRange(s.GetRootGameObjects().Select(g => g.transform));
            }
            roots = list;
        }
        foreach (var r in roots) Dump(r, 0, depth, comps, sb);
        return sb.ToString();
    }

    static void Dump(Transform t, int lvl, int max, bool comps, StringBuilder sb)
    {
        sb.Append(new string(' ', lvl * 2)).Append(t.name);
        if (!t.gameObject.activeSelf) sb.Append(" (inativo)");
        if (comps)
            sb.Append("  [" + string.Join(", ", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name)) + "]");
        sb.AppendLine();
        if (lvl + 1 >= max) { if (t.childCount > 0) sb.AppendLine(new string(' ', (lvl + 1) * 2) + "... (" + t.childCount + " filhos)"); return; }
        foreach (Transform c in t) Dump(c, lvl + 1, max, comps, sb);
    }

    static string Inspect(NameValueCollection q)
    {
        var g = Go(q);
        var sb = new StringBuilder(PathOf(g) + "  ativo=" + g.activeSelf + " tag=" + g.tag + " layer=" + LayerMask.LayerToName(g.layer) + "\n");
        if (q["component"] == null)
        {
            var t = g.transform;
            sb.AppendLine("pos=" + V(t.position) + " localPos=" + V(t.localPosition) + " rot=" + V(t.eulerAngles) + " scale=" + V(t.localScale));
            var rends = g.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rends.Length > 0)
            {
                var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                sb.AppendLine("bounds min=" + V(b.min) + " max=" + V(b.max) + " size=" + V(b.size));
            }
            sb.AppendLine("componentes:");
            foreach (var c in g.GetComponents<Component>()) sb.AppendLine("  " + (c ? c.GetType().FullName : "(script ausente)"));
            return sb.ToString();
        }
        int maxDepth = q["depth"] != null ? int.Parse(q["depth"]) : 3;
        var so = new SerializedObject(Comp(g, q["component"]));
        var p = so.GetIterator();
        bool enter = true;
        while (p.NextVisible(enter))
        {
            sb.Append(new string(' ', p.depth * 2)).Append(p.propertyPath).Append(" (").Append(p.propertyType).Append(") = ").AppendLine(Val(p));
            enter = p.propertyType == SerializedPropertyType.Generic && p.depth < maxDepth && !(p.isArray && p.arraySize > 40);
        }
        return sb.ToString();
    }

    static string SetProp(NameValueCollection q)
    {
        var g = Go(q);
        var c = Comp(g, Req(q, "component"));
        var so = new SerializedObject(c);
        var p = so.FindProperty(Req(q, "prop")) ?? throw new Exception("propriedade nao encontrada; use inspect para ver os nomes (ex: m_LocalPosition, velocidade)");
        string v = q["value"] ?? "";
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.ArraySize: p.longValue = long.Parse(v, Inv); break;
            case SerializedPropertyType.LayerMask: p.intValue = int.Parse(v, Inv); break;
            case SerializedPropertyType.Boolean: p.boolValue = Bool(v); break;
            case SerializedPropertyType.Float: p.doubleValue = double.Parse(v, Inv); break;
            case SerializedPropertyType.String: p.stringValue = v; break;
            case SerializedPropertyType.Color: p.colorValue = ParseColor(v); break;
            case SerializedPropertyType.Vector2: { var f = F(v); p.vector2Value = new Vector2(f[0], f[1]); break; }
            case SerializedPropertyType.Vector3: { var f = F(v); p.vector3Value = new Vector3(f[0], f[1], f[2]); break; }
            case SerializedPropertyType.Vector4: { var f = F(v); p.vector4Value = new Vector4(f[0], f[1], f[2], f[3]); break; }
            case SerializedPropertyType.Vector2Int: { var f = F(v); p.vector2IntValue = new Vector2Int((int)f[0], (int)f[1]); break; }
            case SerializedPropertyType.Vector3Int: { var f = F(v); p.vector3IntValue = new Vector3Int((int)f[0], (int)f[1], (int)f[2]); break; }
            case SerializedPropertyType.Quaternion: { var f = F(v); p.quaternionValue = Quaternion.Euler(f[0], f[1], f[2]); break; }
            case SerializedPropertyType.Rect: { var f = F(v); p.rectValue = new Rect(f[0], f[1], f[2], f[3]); break; }
            case SerializedPropertyType.Enum:
                {
                    int i = Array.FindIndex(p.enumNames, n => n.Equals(v, StringComparison.OrdinalIgnoreCase));
                    if (i < 0) i = Array.FindIndex(p.enumDisplayNames, n => n.Equals(v, StringComparison.OrdinalIgnoreCase));
                    p.enumValueIndex = i >= 0 ? i : int.Parse(v, Inv);
                    break;
                }
            case SerializedPropertyType.ObjectReference: SetRef(p, v); break;
            default: throw new Exception("tipo nao suportado: " + p.propertyType);
        }
        so.ApplyModifiedProperties();
        Dirty(g);
        return p.propertyPath + " = " + Val(p);
    }

    static void SetRef(SerializedProperty p, string v)
    {
        if (v == "" || v == "null") { p.objectReferenceValue = null; return; }
        string sub = null;
        int k = v.IndexOf("::", StringComparison.Ordinal);
        if (k >= 0) { sub = v.Substring(k + 2); v = v.Substring(0, k); }
        if (v.StartsWith("Assets/") || v.StartsWith("Packages/"))
        {
            var objs = sub == null ? new[] { AssetDatabase.LoadMainAssetAtPath(v) }.Concat(AssetDatabase.LoadAllAssetsAtPath(v)) : AssetDatabase.LoadAllAssetsAtPath(v).Where(o => o && o.name == sub);
            foreach (var o in objs) { if (!o) continue; p.objectReferenceValue = o; if (p.objectReferenceValue) return; }
            throw new Exception("asset nao encontrado/tipo incompativel: " + v);
        }
        var g = FindGo(v);
        var cands = new List<Object>();
        if (sub != null) cands.Add(Comp(g, sub)); else { cands.Add(g); cands.AddRange(g.GetComponents<Component>()); }
        foreach (var o in cands) { p.objectReferenceValue = o; if (p.objectReferenceValue) return; }
        throw new Exception("objeto com tipo incompativel: " + v);
    }

    static string Create(NameValueCollection q)
    {
        GameObject g;
        if (q["prefab"] != null)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(q["prefab"]) ?? throw new Exception("prefab nao encontrado");
            g = EditorApplication.isPlaying ? Object.Instantiate(pf) : (GameObject)PrefabUtility.InstantiatePrefab(pf);
        }
        else
        {
            string type = q["type"] ?? "Empty";
            if (type.Equals("Empty", StringComparison.OrdinalIgnoreCase)) g = new GameObject();
            else g = GameObject.CreatePrimitive((PrimitiveType)Enum.Parse(typeof(PrimitiveType), type, true));
            g.name = type;
        }
        if (q["name"] != null) g.name = q["name"];
        if (!EditorApplication.isPlaying) Undo.RegisterCreatedObjectUndo(g, "Create " + g.name);
        if (!string.IsNullOrEmpty(q["parent"])) g.transform.SetParent(FindGo(q["parent"]).transform, false);
        ApplyTransform(g.transform, q, q["local"] == "1" || !string.IsNullOrEmpty(q["parent"]));
        Dirty(g);
        return "criado: " + PathOf(g);
    }

    static string SetTransform(NameValueCollection q)
    {
        var g = Go(q);
        if (!EditorApplication.isPlaying) Undo.RecordObject(g.transform, "Transform");
        ApplyTransform(g.transform, q, q["local"] == "1");
        Dirty(g);
        var t = g.transform;
        return PathOf(g) + " pos=" + V(t.position) + " rot=" + V(t.eulerAngles) + " scale=" + V(t.localScale);
    }

    static void ApplyTransform(Transform t, NameValueCollection q, bool local)
    {
        if (q["pos"] != null) { var f = F(q["pos"]); var v = new Vector3(f[0], f[1], f[2]); if (local) t.localPosition = v; else t.position = v; }
        if (q["rot"] != null) { var f = F(q["rot"]); var v = Quaternion.Euler(f[0], f[1], f[2]); if (local) t.localRotation = v; else t.rotation = v; }
        if (q["scale"] != null) { var f = F(q["scale"]); t.localScale = f.Length == 1 ? Vector3.one * f[0] : new Vector3(f[0], f[1], f[2]); }
    }

    static string AddComp(NameValueCollection q)
    {
        var g = Go(q);
        var type = FindType(Req(q, "type"), typeof(Component)) ?? throw new Exception("tipo nao encontrado (o script compilou?)");
        if (EditorApplication.isPlaying) g.AddComponent(type); else Undo.AddComponent(g, type);
        Dirty(g);
        return "adicionado " + type.FullName + " em " + PathOf(g);
    }

    static string Parent(NameValueCollection q)
    {
        var g = Go(q);
        Transform np = string.IsNullOrEmpty(q["parent"]) ? null : FindGo(q["parent"]).transform;
        if (EditorApplication.isPlaying) g.transform.SetParent(np, true); else Undo.SetTransformParent(g.transform, np, "Parent");
        Dirty(g);
        return PathOf(g);
    }

    static string Duplicate(NameValueCollection q)
    {
        var g = Go(q);
        var d = Object.Instantiate(g, g.transform.parent);
        d.name = q["name"] ?? g.name + " (copia)";
        if (!EditorApplication.isPlaying) Undo.RegisterCreatedObjectUndo(d, "Duplicate");
        Dirty(d);
        return "criado: " + PathOf(d);
    }

    static string Invoke(NameValueCollection q)
    {
        string mname = Req(q, "method");
        object target = null; Type type;
        if (q["go"] != null) { var c = Comp(Go(q), Req(q, "type")); target = c; type = c.GetType(); }
        else type = FindType(Req(q, "type"), null) ?? throw new Exception("classe nao encontrada");
        const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
        string arg = q["arg"];
        var m = type.GetMethods(bf).FirstOrDefault(x => x.Name == mname && x.GetParameters().Length == (arg == null ? 0 : 1))
                ?? throw new Exception("metodo nao encontrado: " + mname);
        object[] args = null;
        if (arg != null)
        {
            var pt = m.GetParameters()[0].ParameterType;
            args = new[] { pt == typeof(string) ? arg : Convert.ChangeType(arg, pt, Inv) };
        }
        var r = m.Invoke(m.IsStatic ? null : target, args);
        if (target is Component tc) Dirty(tc.gameObject);
        return "ok" + (r != null ? ": " + r : "");
    }

    static string Logs(NameValueCollection q)
    {
        int n = q["n"] != null ? int.Parse(q["n"]) : 50;
        lock (logLock)
        {
            var s = string.Join("\n", logs.Skip(Math.Max(0, logs.Count - n)));
            if (q["clear"] == "1") logs.Clear();
            return s == "" ? "(sem logs)" : s;
        }
    }

    static string Screenshot(NameValueCollection q)
    {
        string path = q["path"] ?? Path.Combine(Path.GetTempPath(), "unity_shot.png");
        string view = q["view"] ?? "camera";
        if (view == "game")
        {
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            EditorApplication.QueuePlayerLoopUpdate();
            return "screenshot do Game View agendado (inclui UI): " + path;
        }
        int w = q["w"] != null ? int.Parse(q["w"]) : 1280, h = q["h"] != null ? int.Parse(q["h"]) : 720;
        Camera cam = view == "scene" ? SceneView.lastActiveSceneView?.camera
                   : (q["go"] != null ? Go(q).GetComponent<Camera>() : (Camera.main ? Camera.main : Object.FindAnyObjectByType<Camera>()));
        if (!cam) throw new Exception("nenhuma camera encontrada");
        var rt = new RenderTexture(w, h, 24);
        // Canvas "Overlay" nao aparece no Render da camera: troca para "Camera" so durante a foto
        var overlays = new List<Canvas>();
        if (q["ui"] != "0")
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if (cv.isRootCanvas && cv.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    overlays.Add(cv);
                    cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = cam.nearClipPlane + 0.05f;
                }
        var prevT = cam.targetTexture; cam.targetTexture = rt;
        if (overlays.Count > 0) Canvas.ForceUpdateCanvases();
        cam.Render(); cam.targetTexture = prevT;
        foreach (var cv in overlays) { cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.worldCamera = null; }
        var prevA = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prevA;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        return "screenshot (camera " + cam.name + ", sem UI overlay): " + path;
    }

    // ---------------- utilitarios ----------------
    static IEnumerable<GameObject> AllObjects()
    {
        var result = new List<GameObject>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            foreach (var r in s.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true)) result.Add(t.gameObject);
        }
        if (EditorApplication.isPlaying)
        {
            var probe = new GameObject("__probe"); Object.DontDestroyOnLoad(probe);
            var roots = probe.scene.GetRootGameObjects(); Object.DestroyImmediate(probe);
            foreach (var r in roots)
                if (r) foreach (var t in r.GetComponentsInChildren<Transform>(true)) result.Add(t.gameObject);
        }
        return result;
    }

    static GameObject Go(NameValueCollection q, string key = "go") => FindGo(Req(q, key));

    static GameObject FindGo(string s)
    {
        var all = AllObjects().ToList();
        var m = all.Where(g => PathOf(g) == s.TrimStart('/')).ToList();   // caminho exato primeiro (ex.: objeto raiz)
        if (m.Count == 0 && !s.Contains("/")) m = all.Where(g => g.name == s).ToList();
        if (m.Count == 0) throw new Exception("GameObject nao encontrado: " + s);
        if (m.Count > 1) throw new Exception("varios objetos com nome '" + s + "', use o caminho completo:\n" + string.Join("\n", m.Select(PathOf).Take(15)));
        return m[0];
    }

    static Component Comp(GameObject g, string type)
    {
        var c = g.GetComponents<Component>().FirstOrDefault(x => x && (x.GetType().Name.Equals(type, StringComparison.OrdinalIgnoreCase) || x.GetType().FullName == type));
        return c ? c : throw new Exception("componente '" + type + "' nao existe em " + PathOf(g));
    }

    static Type FindType(string n, Type baseType)
    {
        Type best = null;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] ts;
            try { ts = a.GetTypes(); } catch (ReflectionTypeLoadException e) { ts = e.Types.Where(x => x != null).ToArray(); }
            foreach (var t in ts)
            {
                if (t.FullName != n && t.Name != n) continue;
                if (baseType != null && !baseType.IsAssignableFrom(t)) continue;
                if (t.FullName == n || a.GetName().Name.StartsWith("Assembly-CSharp")) return t;
                best ??= t;
            }
        }
        return best;
    }

    static string PathOf(GameObject g)
    {
        var t = g.transform; var s = t.name;
        while (t.parent) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static void Destroy(Object o)
    {
        if (EditorApplication.isPlaying) Object.Destroy(o); else Undo.DestroyObjectImmediate(o);
    }

    static void Dirty(GameObject g)
    {
        if (!EditorApplication.isPlaying && g && g.scene.IsValid()) EditorSceneManager.MarkSceneDirty(g.scene);
    }

    static void NotPlaying() { if (EditorApplication.isPlaying) throw new Exception("pare o Play Mode primeiro (/stop)"); }
    static string Req(NameValueCollection q, string k) => q[k] ?? throw new Exception("parametro obrigatorio: " + k);
    static bool Bool(string v) => v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase) || v.Equals("sim", StringComparison.OrdinalIgnoreCase);
    static float[] F(string v) => v.Split(',').Select(x => float.Parse(x.Trim(), Inv)).ToArray();
    static string V(Vector3 v) => v.x.ToString("0.###", Inv) + "," + v.y.ToString("0.###", Inv) + "," + v.z.ToString("0.###", Inv);

    static Color ParseColor(string v)
    {
        if (!v.Contains(",") && ColorUtility.TryParseHtmlString(v.StartsWith("#") ? v : "#" + v, out var c)) return c;
        var f = F(v);
        return new Color(f[0], f[1], f[2], f.Length > 3 ? f[3] : 1f);
    }

    static string Val(SerializedProperty p)
    {
        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer: return p.longValue.ToString(Inv);
            case SerializedPropertyType.ArraySize:
            case SerializedPropertyType.LayerMask: return p.intValue.ToString(Inv);
            case SerializedPropertyType.Boolean: return p.boolValue.ToString();
            case SerializedPropertyType.Float: return p.doubleValue.ToString("0.####", Inv);
            case SerializedPropertyType.String: return "\"" + p.stringValue + "\"";
            case SerializedPropertyType.Color: return "#" + ColorUtility.ToHtmlStringRGBA(p.colorValue);
            case SerializedPropertyType.Enum: return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumNames.Length ? p.enumNames[p.enumValueIndex] : p.intValue.ToString();
            case SerializedPropertyType.Vector2: return p.vector2Value.ToString();
            case SerializedPropertyType.Vector3: return V(p.vector3Value);
            case SerializedPropertyType.Vector4: return p.vector4Value.ToString();
            case SerializedPropertyType.Vector2Int: return p.vector2IntValue.ToString();
            case SerializedPropertyType.Vector3Int: return p.vector3IntValue.ToString();
            case SerializedPropertyType.Quaternion: return "euler " + V(p.quaternionValue.eulerAngles);
            case SerializedPropertyType.Rect: return p.rectValue.ToString();
            case SerializedPropertyType.ObjectReference:
                {
                    var o = p.objectReferenceValue;
                    if (!o) return "null";
                    string ap = AssetDatabase.GetAssetPath(o);
                    if (ap != "") return o.name + " <" + o.GetType().Name + "> " + ap;
                    var go = o is Component cc ? cc.gameObject : o as GameObject;
                    return o.name + " <" + o.GetType().Name + ">" + (go ? " cena:" + PathOf(go) : "");
                }
            default: return p.isArray ? "[" + p.arraySize + " itens]" : "";
        }
    }
}
#endif
