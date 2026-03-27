using SkeletonStreamer.Utils;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace SkeletonStreamer.Skeleton
{
    public interface ISkeletonParser
    {
        SkeletonData GetSkeletonData();
    }

    public abstract class SkeletonParserBase : ISkeletonParser
    {
        protected readonly Atom _atom;

        protected SkeletonParserBase(Atom atom)
        {
            _atom = atom;
        }

        public abstract SkeletonData GetSkeletonData();

        protected long GetTimestampMs()
        {
            return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalMilliseconds;
        }
    }

    public static class SkeletonParserFactory
    {
        public static bool TryCreate(Atom atom, out ISkeletonParser parser)
        {
            parser = null;
            if (atom == null)
            {
                return false;
            }

            if (atom.type == "Person")
            {
                var selector = atom.GetComponentInChildren<DAZCharacterSelector>();
                if (selector == null)
                {
                    return false;
                }

                switch (selector.gender)
                {
                    case DAZCharacterSelector.Gender.Female:
                        parser = new FemaleSkeletonParser(atom);
                        return true;
                    case DAZCharacterSelector.Gender.Male:
                        parser = new MaleSkeletonParser(atom);
                        return true;
                    default:
                        return false;
                }
            }

            if (atom.type.Equals("Dildo", StringComparison.OrdinalIgnoreCase))
            {
                parser = new DildoSkeletonParser(atom);
                return true;
            }

            return false;
        }
    }
}
