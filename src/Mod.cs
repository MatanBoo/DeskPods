using System;
using System.Reflection;

// Reflection bridge from the core host to a loaded module DLL.
// DeskPods.exe never references the module assemblies at compile time.
static class Mod
{
    public static string Last = "";
    const BindingFlags AllStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy;
    const BindingFlags AllInst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public static Type TypeOf(string id, string type)
    {
        try
        {
            var asm = Modules.Asm(id);
            if (asm == null) return null;
            Type t = asm.GetType(type);
            if (t != null) return t;
            try { return asm.ManifestModule.GetType(type); } catch { return null; }
        }
        catch { return null; }
    }

    static object Unwrap(object a)
    {
        if (a == null) return null;
        try
        {
            FieldInfo f = a.GetType().GetField("Inner", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && f.FieldType == typeof(object))
            {
                object inner = f.GetValue(a);
                if (inner != null) return inner;
            }
        }
        catch { }
        return a;
    }

    static object[] UnwrapArgs(object[] args)
    {
        if (args == null) return args;
        for (int i = 0; i < args.Length; i++) args[i] = Unwrap(args[i]);
        return args;
    }

    public static object Call(string id, string type, string method, params object[] args)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null) { Last = id + "." + type + "." + method + " type missing"; return null; }
            args = UnwrapArgs(args);
            MethodInfo m = Find(t, method, args, AllStatic);
            if (m == null) { Last = id + "." + type + "." + method + " missing on " + t.Assembly.GetName().Name; return null; }
            object r = m.Invoke(null, args);
            Last = id + "." + type + "." + method + " -> " + m.DeclaringType.Assembly.GetName().Name + " ret=" + (r == null ? "null" : r.GetType().FullName) + " sig=" + m.ReturnType.FullName;
            return r;
        }
        catch (TargetInvocationException ex) { throw ex.InnerException ?? ex; }
    }

    public static T Call<T>(string id, string type, string method, T fallback, params object[] args)
    {
        object r = Call(id, type, method, args);
        if (r == null) return fallback;
        try { return (T)r; } catch { return fallback; }
    }

    public static object Get(string id, string type, string name)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null) return null;
            FieldInfo f = t.GetField(name, AllStatic);
            if (f != null) return f.GetValue(null);
            PropertyInfo p = t.GetProperty(name, AllStatic);
            return p == null ? null : p.GetValue(null, null);
        }
        catch { return null; }
    }

    public static T Get<T>(string id, string type, string name, T fallback)
    {
        object r = Get(id, type, name);
        if (r == null) return fallback;
        try { return (T)r; } catch { return fallback; }
    }

    public static void Set(string id, string type, string name, object value)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null) return;
            FieldInfo f = t.GetField(name, AllStatic);
            value = Unwrap(value);
            if (f != null) { f.SetValue(null, value); return; }
            PropertyInfo p = t.GetProperty(name, AllStatic);
            if (p != null) p.SetValue(null, value, null);
        }
        catch { }
    }

    public static object CallOut(string id, string type, string method, object[] args, int[] outIndexes)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null) return null;
            args = UnwrapArgs(args);
            MethodInfo m = Find(t, method, args, AllStatic);
            if (m == null) return null;
            return m.Invoke(null, args);
        }
        catch (TargetInvocationException ex) { throw ex.InnerException ?? ex; }
    }

    public static object CallInstance(object inner, string method, params object[] args)
    {
        try
        {
            if (inner == null) return null;
            inner = Unwrap(inner);
            args = UnwrapArgs(args);
            MethodInfo m = Find(inner.GetType(), method, args, AllInst);
            if (m == null) return null;
            return m.Invoke(inner, args);
        }
        catch (TargetInvocationException ex) { throw ex.InnerException ?? ex; }
    }

    public static object CallInstanceOut(object inner, string method, object[] args)
    {
        return CallInstance(inner, method, args);
    }

    public static T GetInstance<T>(object inner, string name, T fallback)
    {
        try
        {
            if (inner == null) return fallback;
            inner = Unwrap(inner);
            Type t = inner.GetType();
            FieldInfo f = t.GetField(name, AllInst);
            object r = f != null ? f.GetValue(inner) : null;
            if (f == null)
            {
                PropertyInfo p = t.GetProperty(name, AllInst);
                if (p != null) r = p.GetValue(inner, null);
            }
            if (r == null) return fallback;
            try { return (T)r; } catch { return fallback; }
        }
        catch { return fallback; }
    }

    public static void SetInstance(object inner, string name, object value)
    {
        try
        {
            if (inner == null) return;
            inner = Unwrap(inner);
            value = Unwrap(value);
            Type t = inner.GetType();
            FieldInfo f = t.GetField(name, AllInst);
            if (f != null) { f.SetValue(inner, value); return; }
            PropertyInfo p = t.GetProperty(name, AllInst);
            if (p != null) p.SetValue(inner, value, null);
        }
        catch { }
    }

    static MethodInfo Find(Type t, string method, object[] args, BindingFlags flags)
    {
        int n = args == null ? 0 : args.Length;
        MethodInfo[] ms = t.GetMethods(flags);
        MethodInfo loose = null;
        for (int i = 0; i < ms.Length; i++)
        {
            if (ms[i].Name != method) continue;
            ParameterInfo[] ps = ms[i].GetParameters();
            if (ps.Length != n) continue;
            bool ok = true;
            for (int k = 0; k < n; k++)
            {
                if (args[k] == null) continue;
                Type pt = ps[k].ParameterType;
                if (pt.IsByRef) pt = pt.GetElementType();
                if (!pt.IsInstanceOfType(args[k]) && !(pt.IsValueType && args[k] != null && pt == args[k].GetType()))
                { ok = false; break; }
            }
            if (ok) return ms[i];
            if (loose == null) loose = ms[i];
        }
        return loose;
    }

    public static void AddEvent(string id, string type, string ev, Delegate handler)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null || handler == null) return;
            EventInfo e = t.GetEvent(ev, AllStatic);
            if (e != null) e.AddEventHandler(null, handler);
        }
        catch { }
    }

    public static void RemoveEvent(string id, string type, string ev, Delegate handler)
    {
        try
        {
            Type t = TypeOf(id, type);
            if (t == null || handler == null) return;
            EventInfo e = t.GetEvent(ev, AllStatic);
            if (e != null) e.RemoveEventHandler(null, handler);
        }
        catch { }
    }
}
