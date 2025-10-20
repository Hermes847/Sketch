using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class Test : MonoBehaviour
{
    public class MyClass
    {
        public int x;
        public int y;
    }

    public static Func<object, TField> BuildGetter<TField>(FieldInfo field)
    {
        var dm = new DynamicMethod(
            $"Get_{field.DeclaringType!.Name}_{field.Name}",
            typeof(TField),
            new[] { typeof(object) });

        var il = dm.GetILGenerator();

        if (!field.IsStatic)
        {
            il.Emit(OpCodes.Ldarg_0); // this
            il.Emit(OpCodes.Castclass, field.DeclaringType);
            il.Emit(OpCodes.Ldfld, field); // -> field
        }
        else
        {
            il.Emit(OpCodes.Ldsfld, field); // static field
        }

        il.Emit(OpCodes.Ret);
        return (Func<object, TField>)dm.CreateDelegate(typeof(Func<object, TField>));
    }

    void Start()
    {
        var obj = new MyClass() { x = 1 };
        var type = typeof(MyClass);
        var f = type.GetField("x");
        var getter = BuildGetter<int>(f);
        var sp = new Stopwatch();
        sp.Start();
        for (int i = 0; i < 10000000; i++)
        {
            var a = obj.x;
        }
        sp.Stop();
        Debug.Log(sp.Elapsed);
        sp.Restart();
        for (int i = 0; i < 10000000; i++)
        {
            var a = getter(obj);
        }
        sp.Stop();
        Debug.Log(sp.Elapsed);
        
    }
}