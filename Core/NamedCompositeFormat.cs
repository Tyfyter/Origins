using PegasusLib.DynamicCode;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Text.RegularExpressions;

namespace Origins.Core;
public class NamedCompositeFormat<T> : IMoveToPegFlag {
	static readonly Regex regex = new("(?:(?<!\\})(?:\\{\\{)+\\w+(?:\\}\\})+(?!\\}))|\\{(?<name>\\w+)\\}", RegexOptions.Compiled);
	readonly Parameter[] parameters;
	readonly object[] current;
	readonly CompositeFormat format;
	public NamedCompositeFormat(string format) : this(format, regex) { }
	public NamedCompositeFormat(string format, Regex regex) {
		List<Parameter> parameters = [];
		this.format = CompositeFormat.Parse(regex.Replace(format, (match) => {
			Group group = match.Groups["name"];
			if (group.Success) {
				for (int i = 0; i < parameters.Count; i++) {
					if (parameters[i].Name == group.Value) return $"{{{i}}}";
				}
				parameters.Add(new(group.Value));
				return $"{{{parameters.Count - 1}}}";
			}
			return match.Value;
		}));
		this.parameters = parameters.ToArray();
		current = new string[parameters.Count];
	}
	public string Format(T obj) {
		for (int i = 0; i < parameters.Length; i++) current[i] = parameters[i].Evaluator(obj).ToString() ?? "null";
		return string.Format(CultureInfo.InvariantCulture, format, current);
	}
	public string Unformatted([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string delimiterFormat = "{{{0}}}") {
		for (int i = 0; i < parameters.Length; i++) current[i] = string.Format(delimiterFormat, parameters[i].Name);
		return string.Format(CultureInfo.InvariantCulture, format, current);
	}
	public override string ToString() {
		object[] current = ArrayPool<object>.Shared.Rent(parameters.Length);
		try {
			for (int i = 0; i < parameters.Length; i++) current[i] = $"{{{parameters[i].Name}}}";
			return string.Format(CultureInfo.InvariantCulture, format, current);
		} finally {
			ArrayPool<object>.Shared.Return(current, true);
		}
	}
	record struct Parameter(string Name, Func<T, object> Evaluator) {
		public Parameter(string name) : this(name, CreateEvaluator(name)) { }
		public override readonly string ToString() => $"{typeof(T).Name}.{Name}";
	}
	static readonly Instr doNothing = (Action<ILGenerator>)(gen => { });
	static Func<T, object> CreateEvaluator(string name) {
		Instr[] instructions;
		Instr ldArg = typeof(T).IsValueType ? new Instr(OpCodes.Ldarga, 0) : OpCodes.Ldarg_0;
		Instr box = doNothing;
		switch (typeof(T).GetMember(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Single(m => m is not MethodInfo meth || meth.GetParameters().Length == 0)) {
			case FieldInfo field:
			instructions = [new(OpCodes.Ldfld, field)];
			if (field.FieldType.IsValueType) box = new(OpCodes.Box, field.FieldType);
			ldArg = OpCodes.Ldarg_0;
			break;

			case PropertyInfo property:
			if (property.GetMethod is null) throw new NotSupportedException($"{property} does not have a getter");
			if (property.PropertyType == typeof(string) && property.DeclaringType == typeof(T) && !typeof(T).IsValueType) return property.GetMethod.CreateDelegate<Func<T, string>>();
			instructions = [
				new(property.GetMethod.IsVirtual ? OpCodes.Callvirt: OpCodes.Call, property.GetMethod),
			];
			if (property.PropertyType.IsValueType) box = new(OpCodes.Box, property.PropertyType);
			break;

			case MethodInfo method:
			if (method.ReturnType == typeof(string) && method.DeclaringType == typeof(T) && !typeof(T).IsValueType) return method.CreateDelegate<Func<T, string>>();
			if (method.IsVirtual && typeof(T).IsValueType) {
				instructions = [
					new(OpCodes.Constrained, typeof(T)),
					new(OpCodes.Callvirt, method),
				];
			} else {
				instructions = [
					new(method.IsVirtual ? OpCodes.Callvirt : OpCodes.Call, method),
				];
			}
			if (method.ReturnType.IsValueType) box = new(OpCodes.Box, method.ReturnType);
			break;

			case MemberInfo other:
			throw new NotSupportedException($"{other.Name} is unsupported member type {other.MemberType}");

			case null:
			throw new KeyNotFoundException($"{typeof(T)} does not contain an instance definition for {name}");
		}
		return PegasusLib.PegasusLib.Compile<Func<T, string>>(name, [
			ldArg,
			..instructions,
			box,
			OpCodes.Ret
		]);
	}
}