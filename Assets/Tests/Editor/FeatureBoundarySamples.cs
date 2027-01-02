using System;
using System.Collections.Generic;

// FeatureBoundaryTests가 읽는 시료. 실행하지 않고 컴파일 결과만 검사한다.
// 기능 이름과 계층을 네임스페이스로 구분하므로 이 파일만 폴더와 네임스페이스가 다르다.
namespace Tatica.Tests.Editor.BoundarySamples.First.Domain.Contracts
{
    public interface IPublicContract
    {
    }

    public enum PublicValue
    {
        None,
    }
}

namespace Tatica.Tests.Editor.BoundarySamples.First.Domain
{
    public class InternalState
    {
        public class Detail
        {
        }

        public static void Change()
        {
        }
    }

    public interface IInternalRule
    {
    }

    public class InternalException : Exception
    {
    }

    public class InternalAttribute : Attribute
    {
    }
}

namespace Tatica.Tests.Editor.BoundarySamples.Second.Domain
{
    using First.Domain;
    using First.Domain.Contracts;

    public class TypeHolderAttribute : Attribute
    {
        public TypeHolderAttribute(params Type[] types)
        {
        }
    }

    public class UsesBase : InternalState
    {
    }

    public class UsesInterface : IInternalRule
    {
    }

    public class UsesField
    {
        public InternalState[] States;
    }

    public class UsesProperty
    {
        public InternalState State => null;
    }

    public abstract class UsesEvent
    {
        public abstract event Action<InternalState> Changed;
    }

    public class UsesParameter
    {
        public void Read(ref InternalState state)
        {
        }
    }

    public class UsesGenericArgument
    {
        public Dictionary<string, List<InternalState>> Read()
        {
            return null;
        }
    }

    public class UsesConstraint<T> where T : InternalState
    {
    }

    [Internal]
    public class UsesAttribute
    {
    }

    [TypeHolder(typeof(string), typeof(InternalState))]
    public class UsesAttributeArgument
    {
    }

    public class UsesStaticCall
    {
        public void Run()
        {
            InternalState.Change();
        }
    }

    public class UsesCreation
    {
        public object Run()
        {
            return new InternalState();
        }
    }

    public class UsesTypeOf
    {
        public string Run()
        {
            return typeof(InternalState).Name;
        }
    }

    public class UsesCatch
    {
        public void Run()
        {
            try
            {
                GC.KeepAlive(this);
            }
            catch (InternalException)
            {
            }
        }
    }

    public class UsesLambda
    {
        public Func<object> Run()
        {
            return () => new InternalState();
        }
    }

    public class UsesNestedType
    {
        public object Run()
        {
            return new InternalState.Detail();
        }
    }

    public class UsesContract : IPublicContract
    {
        public PublicValue Value { get; set; }

        public List<IPublicContract> Read()
        {
            return new List<IPublicContract> { this };
        }
    }

    public class UsesOwnFeature : UsesField
    {
        public object Run()
        {
            return new UsesBase();
        }
    }
}
