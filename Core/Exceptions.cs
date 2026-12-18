using Origins.NPCs;
using System;

namespace Origins.Core.Exceptions;
[Serializable]
public class OroborosException(string message) : Exception(message) {
	public OroborosException(Worm segment) : this($"Infinitely looping worm: {Worm.WormIterator.PrintLoop(segment)}") { }
}