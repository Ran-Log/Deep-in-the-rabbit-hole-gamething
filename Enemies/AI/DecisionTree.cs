using System;

// Árbol de decisión de la clase 13 (Decision Making): los if-then anidados, como objetos.
// T es quien decide: un Enemy en el juego, cualquier cosa en los tests. Sin Godot, para
// poder probarlo en GameLogic.Tests.

/// <summary>Un nodo del árbol. Decidir siempre termina en una hoja (ActionNode).</summary>
public abstract class DecisionTreeNode<T>
{
	public abstract ActionNode<T> Decide(T obj);
}

/// <summary>Hoja: la acción elegida. Quien usa el árbol hace un switch sobre Name.</summary>
public sealed class ActionNode<T> : DecisionTreeNode<T>
{
	public ActionNode(string name)
	{
		Name = name;
	}

	public string Name { get; }

	public override ActionNode<T> Decide(T obj)
	{
		return this;
	}
}

/// <summary>Nodo de decisión: elige una rama y le pasa la decisión (recursión).</summary>
public abstract class DecisionNode<T> : DecisionTreeNode<T>
{
	public override ActionNode<T> Decide(T obj)
	{
		return GetBranch(obj).Decide(obj);
	}

	protected abstract DecisionTreeNode<T> GetBranch(T obj);
}

/// <summary>Decisión de sí o no. Un AND o un OR se arma con la forma del árbol, no con lógica.</summary>
public abstract class BinaryDecision<T> : DecisionNode<T>
{
	public DecisionTreeNode<T> YesNode { get; set; }
	public DecisionTreeNode<T> NoNode { get; set; }

	protected override DecisionTreeNode<T> GetBranch(T obj)
	{
		return Evaluate(obj) ? YesNode : NoNode;
	}

	protected abstract bool Evaluate(T obj);
}

/// <summary>ObjectDecision de la clase: la prueba es una función (ej. "¿el jugador está cerca?").</summary>
public sealed class ObjectDecision<T> : BinaryDecision<T>
{
	private readonly Func<T, bool> evaluator;

	public ObjectDecision(Func<T, bool> evaluator)
	{
		this.evaluator = evaluator;
	}

	protected override bool Evaluate(T obj)
	{
		return evaluator(obj);
	}
}

/// <summary>DoubleDecision de la clase: ¿el valor está entre MinValue y MaxValue?</summary>
public sealed class DoubleDecision<T> : BinaryDecision<T>
{
	private readonly Func<T, double> testValue;

	public DoubleDecision(Func<T, double> testValue, double minValue, double maxValue)
	{
		this.testValue = testValue;
		MinValue = minValue;
		MaxValue = maxValue;
	}

	public double MinValue { get; }
	public double MaxValue { get; }

	protected override bool Evaluate(T obj)
	{
		double value = testValue(obj);
		return MaxValue >= value && value >= MinValue;
	}
}
