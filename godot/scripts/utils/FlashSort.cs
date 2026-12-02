/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/. */

// Ported from Adobe's avmplus, core/ArrayClass.cpp, ArraySort::qsort
// Vector.sort uses this sort (the comment on line 188 of VectorImpl.as)

/* Why: BTD5's comparators never return 0, so tie order depends on 
 * how Flash handles sorting. List.Sort handles these comparators
 * differently and could throw an exception. */

/* Changes:
 * direct swaps instead of an index array
 * no undefined handling */

// https://github.com/adobe/avmplus/blob/master/core/ArrayClass.cpp#L637
// https://github.com/adobe/avmplus/blob/master/core/VectorImpl.as#L188

using System;
using System.Collections.Generic;

public static class FlashSort
{
	private struct Frame
	{
		public uint Lo;
		public uint Hi;
	}

	private static int CompareAt<T>(List<T> list, Comparison<T> compare, uint j, uint k)
	{
		return compare(list[(int)j], list[(int)k]);
	}

	private static void SwapAt<T>(List<T> list, uint j, uint k)
	{
		(list[(int)j], list[(int)k]) = (list[(int)k], list[(int)j]);
	}

	public static void Sort<T>(List<T> list, Comparison<T> compare)
	{
		if (list.Count < 2)
		{
			return;
		}

		uint lo = 0;
		uint hi = (uint)list.Count - 1;

		uint size;
		Span<Frame> stk = stackalloc Frame[33];
		int stkptr = 0;

		if (lo >= hi)
		{
			return;
		}

	recurse:

		size = (hi - lo) + 1;

		if (size < 4)
		{
			if (size == 3)
			{
				if (CompareAt(list, compare, lo, lo + 1) > 0)
				{
					SwapAt(list, lo, lo + 1);
					if (CompareAt(list, compare, lo + 1, lo + 2) > 0)
					{
						SwapAt(list, lo + 1, lo + 2);
						if (CompareAt(list, compare, lo, lo + 1) > 0)
						{
							SwapAt(list, lo, lo + 1);
						}
					}
				}
				else
				{
					if (CompareAt(list, compare, lo + 1, lo + 2) > 0)
					{
						SwapAt(list, lo + 1, lo + 2);
						if (CompareAt(list, compare, lo, lo + 1) > 0)
						{
							SwapAt(list, lo, lo + 1);
						}
					}
				}
			}
			else if (size == 2)
			{
				if (CompareAt(list, compare, lo, lo + 1) > 0)
				{
					SwapAt(list, lo, lo + 1);
				}
			}
		}
		else
		{
			uint pivot = lo + (size / 2);
			SwapAt(list, pivot, lo);

			uint left = lo;
			uint right = hi + 1;

			for (; ; )
			{
				do
				{
					left++;
				} while ((left <= hi) && (CompareAt(list, compare, left, lo) <= 0));

				do
				{
					right--;
				} while ((right > lo) && (CompareAt(list, compare, right, lo) >= 0));

				if (right < left)
				{
					break;
				}

				SwapAt(list, left, right);
			}

			SwapAt(list, lo, right);

			if (unchecked(right - 1 - lo) >= unchecked(hi - left))
			{
				if ((lo + 1) < right)
				{
					stk[stkptr].Lo = lo;
					stk[stkptr].Hi = right - 1;
					++stkptr;
				}

				if (left < hi)
				{
					lo = left;
					goto recurse;
				}
			}
			else
			{
				if (left < hi)
				{
					stk[stkptr].Lo = left;
					stk[stkptr].Hi = hi;
					++stkptr;
				}

				if ((lo + 1) < right)
				{
					hi = right - 1;
					goto recurse;
				}
			}
		}

		if (--stkptr >= 0)
		{
			lo = stk[stkptr].Lo;
			hi = stk[stkptr].Hi;
			goto recurse;
		}

		return;
	}
}
