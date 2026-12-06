using System;
using System.Collections.Frozen;
using System.Data;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;

namespace LangTest
{
    using rule = (string word, 品詞 type, System.Func<string, (string, byte)[]> tosh, RuleArge arge);
    using RuleArge_Chat = System.Func<RuleArge, 品詞, System.Collections.Frozen.FrozenSet<品詞>?>;
    using wchoise = System.Func<string, (string, byte)[]>;
    using wchoise_a = (string, byte)[];
    using wchoise_b = (string, byte[])[];

    public static partial class Program
    {
        public static string Start(string? text)
        {            
            if (text is null) text = "私は書けなかった";

            var dict = Japanese.Dict;
            var set = Japanese.Rule;

            var lattice = BuildLattice(text, dict);
            var rt = EnumeratePaths(lattice, text.Length).ToList();
            int worcount = 1;

            {
                List<int> rema = new();
                for (int i = 0; i < rt.Count; i++)
                {
                    if (rt[i].Any(x => x.Pos is 品詞.不明)) rema.Add(i);
                }

                if (rt.Count > rema.Count)
                {
                    for (int i = rema.Count - 1; i >= 0; i--)
                    {
                        rt.RemoveAt(rema[i]);
                    }
                }

                for (int i = 0; i < rt.Count; i++)
                {
                    if (rt.Count > worcount) worcount = rt.Count;
                }
            }

            const int stack_size = 100000;

            基底語[] ligh = new 基底語[stack_size];
            単語[] qfhr = new 単語[stack_size];
            PutInfo[] puti = new PutInfo[stack_size];

            int count_puti = 0;
            int locat_qfhr = 0; // token_count * num_of
            int locat_ligh = 0;

            int rooten = rt.Count();
            int thig_size = stack_size / rooten;
            int popup = 0; // rt reading index

            for (int rt_count = 0; rt_count < rt.Count; rt_count++)
            {
                var path = rt[rt_count];

                int token_count = path.Count;
                int token_count2 = token_count * token_count;

                int wh2 = 1;
                foreach (var qee in path)
                {
                    wh2 *= Japanese.Tokenize_Num(qee.Pos, qee.Kid[0]);
                }

                int cter = 1;
                var song = qfhr.AsSpan(locat_qfhr);

                RuleArge[] song2 = new RuleArge[token_count];
                for (int i = 0; i < token_count; i++)
                {
                    var item = Japanese.Tokenize(path[i].Pos, path[i].Kid[0])[0];
                    song[i] = Japanese.Tokenize(path[i].Pos, path[i].Kid[0])[0];
                    song2[i] = path[i].Arge;
                }
                for (int i = 0; i < token_count; i++)
                {
                    var item = Japanese.Tokenize(path[i].Pos, path[i].Kid[0]);
                    var cter_dash = cter;
                    for (int j = 1; j < item.Length; j++)
                    {
                        var from = song.Slice(0, cter * token_count);
                        var dest = song.Slice(cter_dash * token_count, cter * token_count);

                        from.CopyTo(dest);

                        for (int h = 0; h < cter; h++)
                        {
                            dest[h * token_count + i] = item[j];
                        }

                        cter_dash += cter;
                    }
                    cter = cter_dash;
                }

                if (cter != wh2) throw new Exception();

#if TEST
                int[] logging = new int[7 * cter];
#endif
                var thig = ligh.AsSpan(locat_ligh);

                
                int sum_cinner = 0;
                int status = 0;


                for (cter--; cter >= 0; cter--)
                {
                    ReadOnlySpan<単語> tong = song.Slice(cter * token_count, token_count);

                    var sum = thig.Slice(sum_cinner * token_count); // 無効かどうかは先頭で判断

                    status = 0; //0 : yes, 0xff : no
                    int cinner = 1;

                    //初期化
                    for (int i = 0; i < token_count; i++)
                    {
                        sum[i] = new 基底語() { target = i };
                    }

                    //付属の品詞登録
                    for (int i = 0; i < token_count; i++)
                    {
                        if (tong[i].before is 品詞.助詞 or 品詞.助動詞)
                        {
                            if (i is 0)
                            {
                                status = 0xff;
                                break;
                            }
                            else
                            {
                                var cinner_dash = cinner;
                                for (int j = cinner - 1; j >= 0; j--)
                                {
                                    if (!sum[j * token_count].isValid) continue;

                                    var fg = song2[i].Chat(song2[i], GetCaluedPartOfSentence(tong[i - 1], sum[j * token_count + i - 1]));
                                    if (fg is null || fg.Count is 0)
                                    {
                                        sum[j * token_count].isValid = false;
                                        continue;
                                    }

                                    var _kh = fg.Count - 1;
                                    foreach (var _th in fg)
                                    {
                                        if (_kh is 0)
                                        {
                                            sum[j * token_count + i] = new 基底語() { target = i, addition = new() { expect = new 単語(_th) { after = tong[i].after } } };
                                            break;
                                        }

                                        var from = sum.Slice(j * token_count, token_count);
                                        var dest = sum.Slice(cinner_dash * token_count, token_count);

                                        from.CopyTo(dest);
                                        dest[i] = new 基底語() { target = i, addition = new() { expect = new 単語(_th) { after = tong[i].after } } };

                                        cinner_dash++;

                                        _kh--;
                                    }
                                }
                                cinner = cinner_dash;
                            }
                        }

                    }
                    if (status is not 0)
                    {
                        sum[0].isValid = false;
                        continue;
                    }

                    //無効値を除去
                    var cinner_new = cinner;
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        if (!sum[j * token_count].isValid)
                        {
                            if (j + 1 != cinner_new)
                            {
                                var from = sum.Slice((j + 1) * token_count, (cinner_new - j - 1) * token_count);
                                var dest = sum.Slice(j * token_count, (cinner_new - j) * token_count);

                                from.CopyTo(dest);
                            }

                            sum[(cinner_new - 1) * token_count] = default;

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;


#if TEST
                    logging[cter * 7 + 0] = cinner;
#endif

                    //接続の品詞登録・後範囲推定
                    for (int i = 0; i < token_count; i++)
                    {
                        if (tong[i].before is 品詞.接続詞)
                        {
                            if (i is 0)
                            {
                                status = 0xff;
                                break;
                            }
                            else
                            {
                                var cinner_dash = cinner;
                                for (int j = cinner - 1; j >= 0; j--)
                                {
                                    if (!sum[j * token_count].isValid) continue;

                                    var fg = song2[i].Chat(song2[i], GetCaluedPartOfSentence(tong[i - 1], sum[j * token_count + i - 1]));
                                    if (fg is null)
                                    {
                                        sum[j * token_count].isValid = false;
                                        continue;
                                    }


                                    var uid = GetCaluedWordInfo(tong, sum, i - 1, j * token_count);
                                    bool flag = true;
                                    if (uid.before is 品詞.助動詞 or 品詞.動詞 or 品詞.形容動詞 or 品詞.名動詞 or 品詞.形式動詞)
                                    {
                                        for (int k = i + 1; k < tong.Length; k++)
                                        {
                                            var good = GetCaluedWordInfo(tong, sum, k, j * token_count);
                                            品詞 eee = 品詞.不明;
                                            品詞 bee = 品詞.不明;
                                            if (good.before is 品詞.助動詞 or 品詞.動詞 or 品詞.形容動詞 or 品詞.名動詞 or 品詞.形式動詞)
                                            {
                                                eee = 品詞.形式動詞;
                                                if (uid.before == good.before && uid.before is not 品詞.助動詞) eee = uid.before;

                                                bee = SearchConnectedAfterSupiorior(set.接続時の活用優先, uid.after, good.after);
                                            }
                                            else if (good.Kind == uid.Kind) eee = uid.Kind;

                                            if (eee is not 品詞.不明)
                                            {
                                                if (flag)
                                                {
                                                    sum[j * token_count + i] = new 基底語(sum[j * token_count + i])
                                                    {
                                                        addition = new()
                                                        {
                                                            expect = new 単語(eee) { after = bee },
                                                            end_index = k
                                                        }
                                                    };

                                                    sum[j * token_count + k].tag = (Marker.Connect_End, i);

                                                    flag = !flag;
                                                }
                                                else
                                                {
                                                    var from = sum.Slice(j * token_count, token_count);
                                                    var dest = sum.Slice(cinner_dash * token_count, token_count);

                                                    from.CopyTo(dest);

                                                    dest[i] = new 基底語(dest[i])
                                                    {
                                                        addition = new()
                                                        {
                                                            expect = new 単語(eee) { after = bee },
                                                            end_index = k
                                                        }
                                                    };

                                                    dest[k].tag = (Marker.Connect_End, i);


                                                    cinner_dash++;
                                                }
                                            }
                                        }
                                    }
                                    else if (uid.before is 品詞.名詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.形容詞)
                                    {
                                        for (int k = i + 1; k < path.Count; k++)
                                        {
                                            var rou = GetCaluedWordInfo(tong, sum, k, j * token_count);
                                            品詞 eee = 品詞.不明;
                                            品詞 bee = 品詞.不明;
                                            if (uid.before == rou.before)
                                            {
                                                eee = uid.before;
                                                bee = SearchConnectedAfterSupiorior(set.接続時の活用優先, uid.after, rou.after);
                                            }
                                            else if (uid.Kind == rou.Kind) eee = uid.Kind;

                                            if (eee is not 品詞.不明)
                                            {
                                                if (flag)
                                                {
                                                    sum[j * token_count + i] = new 基底語(sum[j * token_count + i])
                                                    {
                                                        addition = new()
                                                        {
                                                            expect = new 単語(eee) { after = bee },
                                                            end_index = k
                                                        }
                                                    };

                                                    sum[j * token_count + k].tag = (Marker.Connect_End, i);

                                                    flag = !flag;
                                                }
                                                else
                                                {
                                                    var from = sum.Slice(j * token_count, token_count);
                                                    var dest = sum.Slice(cinner_dash * token_count, token_count);

                                                    from.CopyTo(dest);

                                                    dest[i] = new 基底語(dest[i])
                                                    {
                                                        addition = new()
                                                        {
                                                            expect = new 単語(eee) { after = bee },
                                                            end_index = k
                                                        }
                                                    };

                                                    dest[k].tag = (Marker.Connect_End, i);


                                                    cinner_dash++;
                                                }
                                            }
                                        }
                                    }

                                }
                                cinner = cinner_dash;
                            }
                        }

                    }
                    if (status is not 0)
                    {
                        sum[0].isValid = false;
                        continue;
                    }
                    cinner_new = cinner;

                    //無効を除去
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        if (!sum[j * token_count].isValid)
                        {
                            if (j + 1 != cinner_new)
                            {
                                var from = sum.Slice((j + 1) * token_count, (cinner_new - j - 1) * token_count);
                                var dest = sum.Slice(j * token_count, (cinner_new - j) * token_count);

                                from.CopyTo(dest);
                            }

                            sum[(cinner_new - 1) * token_count] = default;

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;


                    //群の想定
                    for (int i = 1; i < token_count; i++)
                    {
                        for (int j = cinner - 1; j >= 0; j--)
                        {
                            int u = i - 1;
                            if (tong[u].before is 品詞.接続詞) continue;

                            if (sum[j * token_count + u].grouped is not -1) u = sum[j * token_count + u].grouped;

                            if (sum[j * token_count + u].tag.Item1 is Marker.Connect_End) u = sum[j * token_count + u].tag.Item2;

                            var g = tong[u].Kind;
                            if (tong[u].before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞) g = (sum[j * token_count + u].addition).expect.Kind;

                            if ((tong[i].before is 品詞.名詞 && g is 品詞.名詞) || (tong[i].before is 品詞.動詞 && g is 品詞.形式動詞 or 品詞.動詞))
                            {
                                sum[j * token_count + i].grouped = u;
                                sum[j * token_count + u].group = new 群要素() { self = u, start = i, end = i, behave = new 単語(tong[i].before) { after = tong[i].after } };
                            }
                        }
                    }


                    //修飾先の推定・単独の判定
                    for (int i = 0; i < token_count; i++)
                    {
                        var cinner_dash = cinner;
                        for (int j = cinner - 1; j >= 0; j--)
                        {
                            //助動詞修飾
                            if (i == path.Count - 1 || tong[i + 1].before is 品詞.接続詞 or 品詞.助詞 or 品詞.助動詞) continue;
                            if (sum[j * token_count + i].tag.Item1 is Marker.Connect_End) continue;

                            //修飾しない場合も想定してすべて複製

                            var gw = GetCaluedWordInfo(tong, sum, i, j * token_count);
                            if (gw.Kind is 品詞.強調詞)
                            {
                                var ff1 = SearchModificablePlace(tong, sum, i + 1, j * token_count, (gw.Kind, gw.Kind));
                                var ff2 = SearchModificablePlace(tong, sum, i + 1, j * token_count, (品詞.形容詞, gw.Kind));
                                var ff3 = SearchModificablePlace(tong, sum, i + 1, j * token_count, (品詞.副詞, gw.Kind));

                                {
                                    for (int kh = 0; kh < ff1.Length; kh++)
                                    {
                                        var from = sum.Slice(j * token_count, token_count);
                                        var dest = sum.Slice(cinner_dash * token_count, token_count);

                                        from.CopyTo(dest);

                                        dest[i].modif = new 修飾語() { behave = gw.Kind, forin = ff1[kh] };

                                        cinner_dash++;
                                    }

                                    if (ff1.Length is 0)
                                    {
                                        for (int kh = 0; kh < ff2.Length; kh++)
                                        {
                                            var from = sum.Slice(j * token_count, token_count);
                                            var dest = sum.Slice(cinner_dash * token_count, token_count);

                                            from.CopyTo(dest);

                                            dest[i].modif = new 修飾語() { behave = 品詞.形容詞, forin = ff2[kh] };

                                            cinner_dash++;
                                        }

                                        for (int kh = 0; kh < ff3.Length; kh++)
                                        {
                                            var from = sum.Slice(j * token_count, token_count);
                                            var dest = sum.Slice(cinner_dash * token_count, token_count);

                                            from.CopyTo(dest);

                                            dest[i].modif = new 修飾語() { behave = (品詞.副詞), forin = ff3[kh] };

                                            cinner_dash++;
                                        }
                                    }
                                }

                            }
                            else if (gw.Kind is 品詞.副詞)
                            {
                                var ff1 = SearchModificablePlace(tong, sum, i + 1, j * token_count, (gw.Kind, gw.Kind));

                                {
                                    for (int kh = 0; kh < ff1.Length; kh++)
                                    {
                                        var from = sum.Slice(j * token_count, token_count);
                                        var dest = sum.Slice(cinner_dash * token_count, token_count);

                                        from.CopyTo(dest);

                                        dest[i].modif = new 修飾語() { behave = gw.Kind, forin = ff1[kh] };

                                        cinner_dash++;
                                    }
                                }

                            }
                            else if (gw.Kind is 品詞.形容詞)
                            {
                                var ff1 = SearchModificablePlace(tong, sum, i + 1, j * token_count, (gw.Kind, gw.Kind));
                                {
                                    for (int kh = 0; kh < ff1.Length; kh++)
                                    {
                                        var from = sum.Slice(j * token_count, token_count);
                                        var dest = sum.Slice(cinner_dash * token_count, token_count);

                                        from.CopyTo(dest);

                                        dest[i].modif = new 修飾語() { behave = gw.Kind, forin = ff1[kh] };

                                        cinner_dash++;
                                    }

                                }

                            }

                        }
                        cinner = cinner_dash;

                    }
                    cinner_new = cinner;

#if TEST
                    logging[cter * 7 + 2] = cinner;
#endif

                    //修飾元 の 探査（インデックスは１を足して保持）
                    int[] ves = new int[cinner * token_count2];
                    for (int j = 0; j < cinner; j++)
                    {
                        var rang = ves.AsSpan(j * token_count2, token_count2);
                        var qee = sum.Slice(j * token_count, token_count);
                        for (int i = token_count - 1; i >= 0; i--)
                        {
                            if (qee[i].modif is null) continue;

                            var t = qee[i].modif.Value.forin * token_count;
                            int f = 0;
                            while (rang[t + f] is not 0) { f++; }
                            rang[t + f] = i + 1;
                        }
                    }


                    //付属・接続 の 範囲特定・並列の除外
                    for (int i = 0; i < token_count; i++)
                    {
                        for (int j = 0; j < cinner; j++)
                        {
                            if (tong[i].before is 品詞.助詞 or 品詞.接続詞 or 品詞.助動詞)
                            {
                                var ty = i - 1;

                                while (sum[j * token_count + ty].grouped is not -1 || sum[j * token_count + ty].tag.Item1 is Marker.Connect_End || ves[j * token_count2 + ty * token_count] is not 0 || tong[ty].before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞)
                                {
                                    while (sum[j * token_count + ty].grouped is not -1)
                                    {
                                        ty = sum[j * token_count + ty].grouped;
                                    }

                                    {
                                        int x = 0;
                                        var y = 0;
                                        while (ves[j * token_count2 + ty * token_count + y] is not 0)
                                        {
                                            x = ves[j * token_count2 + ty * token_count + y];
                                            x--;
                                            if (x < ty) ty = x;
                                        }
                                    }

                                    while (tong[ty].before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞)
                                    {
                                        if (ves[j * token_count2 + ty * token_count] is 0) ty = sum[j * token_count + ty].addition.start_index;
                                        else break;
                                    }

                                    if (sum[j * token_count + ty].tag.Item1 is Marker.Connect_End)
                                    {
                                        ty = sum[j * token_count + ty].tag.Item2;
                                        if (ves[j * token_count2 + ty * token_count] is 0) ty = (sum[j * token_count + ty].addition).start_index;
                                    }
                                }


                                sum[j * token_count + i].addition.start_index = ty;
                            }
                        }
                    }

                    

                    //接続の正規化
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        var state = 0;
                        for (int i = 0; i < token_count; i++)
                        {
                            if (tong[i].before is 品詞.接続詞)
                            {

                                for (int e = i + 1; e <= sum[j * token_count + i].addition.end_index; e++)
                                {
                                    if (tong[e].before is 品詞.接続詞)
                                    {
                                        if (sum[j * token_count + e].addition.end_index > sum[j * token_count + i].addition.end_index)
                                        {
                                            state = 0xff;
                                            break;
                                        }
                                    }

                                    if (sum[j * token_count + e].modif is not null && sum[j * token_count + e].modif.Value.forin > sum[j * token_count + i].addition.end_index)
                                    {
                                        state = 0xff;
                                        break;
                                    }
                                }
                                if (state is 0xff) break;

                                for (int e = sum[j * token_count + i].addition.start_index; e < i; e++)
                                {
                                    if (tong[e].before is 品詞.接続詞)
                                    {
                                        if (sum[j * token_count + e].addition.end_index >= i)
                                        {
                                            state = 0xff;
                                            break;
                                        }
                                    }

                                    if (sum[j * token_count + e].modif is not null && sum[j * token_count + e].modif.Value.forin >= i)
                                    {
                                        state = 0xff;
                                        break;
                                    }
                                }
                                if (state is 0xff) break;
                            }
                        }

                        if (state is not 0)
                        {
                            var from = sum.Slice((j + 1) * token_count, (cinner_new - j) * token_count);
                            var dest = sum.Slice(j * token_count, (cinner_new - j + 1) * token_count);

                            from.CopyTo(dest);

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;

#if TEST
                    logging[cter * 7 + 3] = cinner;
#endif


                    //修飾方向の探査
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        var state = 0;
                        for (int i = 0; i < token_count; i++)
                        {
                            if (sum[j * token_count + i].modif is not null)
                            {
                                var wq = sum[j * token_count + i].modif.Value.forin;
                                for (int gd = i + 1; gd < wq; gd++)
                                {
                                    if (sum[j * token_count + gd].modif is not null && sum[j * token_count + gd].modif.Value.forin > wq)
                                    {
                                        state = 0xff;
                                        break;
                                    }

                                    if (tong[gd].before is 品詞.接続詞 && sum[j * token_count + gd].addition.end_index >= wq)
                                    {
                                        state = 0xfe;
                                        break;
                                    }
                                }
                            }
                            if (state is not 0) break;
                        }

                        if (state is not 0)
                        {
                            var from = sum.Slice((j + 1) * token_count, (cinner_new - j) * token_count);
                            var dest = sum.Slice(j * token_count, (cinner_new - j + 1) * token_count);

                            from.CopyTo(dest);

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;

#if TEST
                    logging[cter * 7 + 4] = cinner;
#endif

                    //接続・付属の開始情報の登録
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        for (int i = 0; i < token_count; i++)
                        {
                            if (tong[i].before is 品詞.助詞 or 品詞.助動詞)
                            {
                                sum[j * token_count + sum[j * token_count + i].addition.start_index].tag = (Marker.Attuch_Start, i);
                            }
                            else if (tong[i].before is 品詞.接続詞)
                            {
                                sum[j * token_count + sum[j * token_count + i].addition.start_index].tag = (Marker.Connect_Start, i);
                            }
                        }

                    }

                    //連続扱い
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        ReadOnlySpan<基底語> qee = sum.Slice(j * token_count, token_count);
                        byte state = 0;
                        for (int i = 0; i < token_count; i++)
                        {
                            if (i + 1 - token_count is not 0)
                            {
                                if (((tong[i].Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞 && qee[i].modif is null)
                                    || (qee[i].tag.Item1 is Marker.Connect_End && (qee[qee[i].tag.Item2].addition).expect.Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞 && qee[qee[i].tag.Item2].modif is null)
                                    || (tong[i].before is 品詞.助詞 or 品詞.助動詞 && (qee[i].addition).expect.Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞 && qee[i].modif is null))
                                && ((tong[i + 1].Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞)
                                    || (qee[i + 1].tag.Item1 is Marker.Connect_Start && (qee[qee[i + 1].tag.Item2].addition).expect.Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞)
                                    || (qee[i + 1].tag.Item1 is Marker.Attuch_Start && (qee[qee[i + 1].tag.Item2].addition).expect.Kind is 品詞.形容詞 or 品詞.形容動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 or 品詞.形式動詞)))
                                {
                                    state = 0xff;
                                    break;
                                }

                            }
                            if (state is not 0) break;
                        }

                        if (state is not 0)
                        {
                            var from = sum.Slice((j + 1) * token_count, (cinner_new - j) * token_count);
                            var dest = sum.Slice(j * token_count, (cinner_new - j + 1) * token_count);

                            from.CopyTo(dest);

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;

#if TEST
                    logging[cter * 7 + 5] = cinner;
#endif


                    //修飾を加味した語順表
                    Span<(品詞, int)> chua = new (品詞, int)[cinner * token_count];
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        var qee = sum.Slice(j * token_count, token_count);
                        var sees = chua.Slice(j * token_count, token_count);
                        for (int i = 0; i < path.Count; i++)
                        {
                            if (i + 1 - path.Count is not 0)
                            {
                                if (path[i + 1].Pos is 品詞.助詞 or 品詞.接続詞) continue;
                                if (path[i + 1].Pos is 品詞.助動詞 && tong[i].Kind is 品詞.動詞 or 品詞.名動詞 or 品詞.形式動詞 or 品詞.形容動詞 or 品詞.助動詞) continue;
                            }
                            if (qee[i].group is not null && qee[i].group.Value.end + 1 - path.Count is not 0)
                            {
                                if (path[qee[i].group.Value.end + 1].Pos is 品詞.助詞 or 品詞.接続詞) continue;
                                if (path[qee[i].group.Value.end + 1].Pos is 品詞.助動詞 && qee[i].group.Value.behave.Kind is 品詞.動詞) continue;
                            }
                            if (i is not 0)
                            {
                                if (qee[i].tag.Item1 is Marker.Connect_End) continue;
                            }
                            if (qee[i].grouped is not -1) continue;

                            if (qee[i].modif is null)
                            {
                                int f = 0;
                                while (sees[f].Item1 is not 0)
                                {
                                    f++;
                                }

                                sees[f] = (GetCaluedWordInfo(tong, sum, i, j * token_count).Kind, i);
                            }

                        }
                    }


                    //最終考慮
                    for (int j = cinner - 1; j >= 0; j--)
                    {
                        byte state = 0;
                        品詞 df = 品詞.不明;
                        var item = chua.Slice(j * token_count, token_count);
                        for (int i = 0; i < token_count; i++)
                        {
                            if (item[i].Item1 is 0) break;

                            if (df is 品詞.名詞 or 品詞.動詞 or 品詞.形容詞 or 品詞.形容動詞 or 品詞.形式動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞 && item[i].Item1 is 品詞.名詞 or 品詞.動詞 or 品詞.形容詞 or 品詞.形容動詞 or 品詞.形式動詞 or 品詞.副詞 or 品詞.強調詞 or 品詞.名動詞)
                            {
                                state = 0xff;
                                break;
                            }
                            if (df is 品詞.名詞 or 品詞.形容詞 or 品詞.副詞 or 品詞.強調詞 && item[i].Item1 is 品詞.助動詞)
                            {
                                state = 0xff;
                                break;
                            }
                            df = item[i].Item1;

                        }

                        if (state is not 0)
                        {
                            if (j + 1 != cinner_new)
                            {
                                var from = sum.Slice((j + 1) * token_count, (cinner_new - j - 1) * token_count);
                                var dest = sum.Slice(j * token_count, (cinner_new - j) * token_count);

                                from.CopyTo(dest);

                                var from2 = chua.Slice((j + 1) * token_count, (cinner_new - j - 1) * token_count);
                                var dest2 = chua.Slice(j * token_count, (cinner_new - j) * token_count);

                                from2.CopyTo(dest2);
                            }

                            sum[(cinner_new - 1) * token_count] = default;
                            chua[(cinner_new - 1) * token_count].Item1 = 0;

                            cinner_new--;
                        }
                    }
                    cinner = cinner_new;


#if TEST
                    logging[cter * 7 + 6] = cinner;
#endif
                    if (cinner is 0) status = 0xf0;


                    //登録
                    for (int j = 0; j < cinner; j++)
                    {
                        puti[count_puti].基底語_start = locat_ligh + (sum_cinner + j) * token_count;
                        puti[count_puti].基底語_len = token_count;

                        puti[count_puti].単語_start = locat_qfhr + cter * token_count;
                        puti[count_puti].単語_len = token_count;

                        puti[count_puti].Edge_index = rt_count;

                        count_puti++;
                    }

                    sum_cinner += cinner;
                }

                if (status is not 0) thig[0].isValid = false;


                locat_qfhr += token_count * wh2;
                locat_ligh += sum_cinner * token_count;
                popup++;

            }


            StringBuilder texc = new(450);
            if (count_puti is 0) 
            {
                texc.Append("該当するものがありませんでした（辞書に登録されていない使われ方がなされています）");
                foreach (var item in rt)
                {
                    texc.Append('\n');
                    foreach (var item2 in item)
                    {
                        texc.Append($"{item2.Word}({item2.Pos}) ");
                    }
                }
            }
            else 
            {
                const int cellWidth = 12;
                for (int index = 0; index < count_puti; index++)
                {
                    var item1 = ligh.AsSpan(puti[index].基底語_start, puti[index].基底語_len);
                    var item3 = qfhr.AsSpan(puti[index].単語_start, puti[index].単語_len);
                    var item4 = rt[puti[index].Edge_index];

                    StringBuilder tex0 = new StringBuilder(item4.Count * (1 + cellWidth) * 5);
                    foreach (var item in item3)
                    {
                        tex0.Append('　');
                        tex0.Append($"{item.before}／{item.after}".SubstEx(cellWidth - 1));
                    }
                    tex0.Append('\n');
                    for (int i = 0; i < item4.Count; i++)
                    {
                        tex0.Append(item4[i].Word.SubstEx(cellWidth));
                    }
                    tex0.Append('\n');
                    List<int> _tar = new List<int>();
                    for (int i = 0; i < item1.Length; i++)
                    {
                        if (item3[i].before is 品詞.助詞 or 品詞.助動詞)
                        {
                            var s = item1[i].addition.start_index * (cellWidth + 1);
                            var e = (i + 1) * (cellWidth + 1);
                            tex0.Append(new string('　', s));
                            var tex4 = new StringBuilder(item4.Count * (1 + cellWidth));
                            tex4.Append(new string('　', s));
                            tex0.Append("｜");
                            tex0.Append(new string('　', (e - s - 1) - 2));
                            tex0.Append("｜");
                            tex4.Append("⊥");
                            string yu = item1[i].addition.expect.before.ToString() + "（付属）";
                            tex4.Append(new string('ー', (e - s - 5 - yu.Length) - 1));
                            tex4.Append("［" + yu + "］ー⊥");
                            tex4.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                            tex4.Append('\n');
                            tex0.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                            tex0.Append('\n');
                            tex0.Append(tex4);
                        }
                        else if (item3[i].before is 品詞.接続詞)
                        {
                            var s = item1[i].addition.start_index * (cellWidth + 1);
                            var e = (item1[i].addition.end_index + 1) * (cellWidth + 1);
                            tex0.Append(new string('　', s));
                            tex0.Append("⊥");
                            string yu = item1[i].addition.expect.Kind.ToString() + "（接続）";
                            var d = ((e - s - 4 - yu.Length) - 1);
                            tex0.Append(new string('ー', d / 2));
                            tex0.Append("［" + yu + "］");
                            tex0.Append(new string('ー', d - d / 2));
                            tex0.Append("⊥");
                            tex0.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                            tex0.Append("\n");
                        }
                        
                        if (item1[i].modif is not null) _tar.Add(i);

                        if (item1[i].group is not null)
                        {
                            var f = i;
                            if (item3[i].before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞) f = item1[i].addition.start_index;

                            var s = f * (cellWidth + 1);
                            var e = (item1[i].group.Value.end + 1) * (cellWidth + 1);
                            tex0.Append(new string('　', s));
                            tex0.Append("⊥");
                            string yu = item1[i].group.Value.behave.before.ToString() + "群";
                            var d = ((e - s - 4 - yu.Length) - 1);
                            tex0.Append(new string('ー', d / 2));
                            tex0.Append("｛" + yu + "｝");
                            tex0.Append(new string('ー', d - d / 2));
                            tex0.Append("⊥");
                            tex0.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                            tex0.Append("\n");
                        }

                        List<int> _rem = new List<int>();
                        for (int j = _tar.Count - 1; j >= 0; j--)
                        {
                            if (item1[_tar[j]].modif.Value.forin - i is 0)
                            {
                                var s = _tar[j] * (cellWidth + 1) + cellWidth / 2;
                                var e = i * (cellWidth + 1) + cellWidth / 2;
                                tex0.Append(new string('　', s));
                                var tex4 = new StringBuilder(item4.Count * (1 + cellWidth));
                                tex4.Append(new string('　', s));
                                tex0.Append("｜"); ;
                                tex0.Append(new string('　', e - s - 2));
                                tex0.Append("｜");
                                tex4.Append("⊥");
                                string yu = "＜" + item1[_tar[j]].modif.Value.behave.ToString() + "修飾＞";
                                tex4.Append(new string('ー', (e - s - 2 - yu.Length)));
                                tex4.Append(yu);
                                tex4.Append("⊥");
                                tex4.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                                tex4.Append("\n");
                                tex0.Append(new string('　', (item1.Length + 1) * (cellWidth + 1) - e));
                                tex0.Append("\n");
                                tex0.Append(tex4);

                                _rem.Add(j);
                            }
                        }
                        for (int j = 0; j < _rem.Count; j++)
                        {
                            _tar.RemoveAt(_rem[j]);
                        }

                        
                    }

                    tex0.Append("\n\n\n");
                    texc.Append(tex0);
                }
            }

            return texc.ToString();
        }


        /// <summary>接続時の活用優先を行う</summary>
        /// <param name="a"><see cref="接続時の活用優先"/></param>
        /// <param name="num1">接続（前）の後品詞</param>
        /// <param name="num2">接続（後）の後品詞</param>
        /// <returns>考慮された<see cref="品詞"/></returns>
        static 品詞 SearchConnectedAfterSupiorior(接続時の活用優先 a, 品詞 num1, 品詞 num2)
        {
            if (a is 接続時の活用優先.末端活用優先) return num2;
            return num1;
        }

        

        /// <summary>付属／接続を考慮した品詞</summary>
        /// <remarks>群情報は考慮されないため、群情報保持以降は使用不可</remarks>
        static 品詞 GetCaluedPartOfSentence(単語 a, 基底語 b)
        {
            if (a.before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞) return b.addition.expect.Kind;
            return a.Kind;
        }

        /// <summary>修飾可能位置の探査</summary>
        /// <param name="index">探査開始位置</param>
        /// <param name="a">修飾語の品詞</param>
        static int[] SearchModificablePlace(ReadOnlySpan<単語> path, ReadOnlySpan<基底語> sum, int index, int pad, (品詞 behave, 品詞 from) a)
        {
            List<int> asu = new List<int>();
            for (int i = index; i < path.Length; i++)
            {
                var adv = GetCaluedWordInfo(path, sum, i, pad);
                if (_対応する品詞の修飾可能な品詞(a).Contains(adv.before) && sum[i + pad].grouped is -1) asu.Add(i);
            }
            return asu.ToArray();
        }

        static 品詞[] _対応する品詞の修飾可能な品詞((品詞 behave, 品詞 from) a)
        {
            return a switch
            {
                (品詞.形容詞, 品詞.強調詞) => new 品詞[] { 品詞.名詞 },
                (品詞.副詞, 品詞.強調詞) => new 品詞[] { 品詞.動詞, 品詞.助動詞 },

                (品詞.形容詞, _) => new 品詞[] { 品詞.名詞, 品詞.名動詞 },
                (品詞.副詞, _) => new 品詞[] { 品詞.動詞, 品詞.助動詞, 品詞.形容動詞, 品詞.形式動詞, 品詞.名動詞 },
                (品詞.強調詞, _) => new 品詞[] { 品詞.形容詞, 品詞.副詞, 品詞.形容動詞 },
                _ => new 品詞[0]
            };
        }


        /// <summary>付属／接続／群を考慮した単語情報</summary>
        static 単語 GetCaluedWordInfo(ReadOnlySpan<単語> path, ReadOnlySpan<基底語> sum, int index, int pad)
        {
            if (sum[index + pad].group is not null) return sum[index + pad].group.Value.behave;
            if (path[index].before is 品詞.助詞 or 品詞.助動詞 or 品詞.接続詞) return (sum[index + pad].addition).expect;
            return path[index];
        }


        static Node BuildLattice(string text, IEnumerable<rule> rules)
        {
            var nodes =
                Enumerable.Range(0, text.Length + 1)
                    .Select(i => new Node
                    {
                        Position = i
                    })
                    .ToArray();

            for (int i = 0; i < text.Length; i++)
            {
                string remain = text[i..];

                bool matched = false;

                foreach (var rule in rules)
                {
                    List<(string, Japanese.活用形[])> m = new();
                    var dddg = Japanese.Normalize(rule.tosh(rule.word), rule.type);
                    foreach (var item in dddg)
                    {
                        if (remain.StartsWith(item.Item1))
                        {
                            m.Add((item.Item1, item.Item2.Select(x => (Japanese.活用形)x).ToArray()));
                        }
                    }

                    if (m.Count is 0) continue;

                    matched = true;

                    foreach (var item in m)
                    {
                        if (rule.type is 品詞.数詞)
                        {
                            var rule_dash = rule;
                            string yh = "";

                            while (true)
                            {
                                yh += rule_dash.word;

                                string remain2 = text[(i + yh.Length)..];
                                var rule3 = rules.Where(x => Japanese.Normalize(x.tosh(x.word), x.type).Any(y => remain2.StartsWith(y.Item1)));
                                byte sta = 0;
                                // 0: after is unknown
                                // 1: after is no-relate
                                // 2: after is only number
                                // 3: after is no-relate and number
                                foreach (var rule4 in rule3)
                                {
                                    if (rule4.type is 品詞.数詞 or 品詞.数単位 or 品詞.数記号)
                                    {
                                        rule_dash = rule4;
                                        sta = 2;
                                    }
                                }
                                if (rule3.Count() > sta / 2) sta++;

                                if (sta % 2 is 1 || sta is 0)
                                {
                                    nodes[i].Next.Add(
                            new Edge
                            {
                                Word = yh,
                                Pos = 品詞.数詞,
                                Kid = item.Item2,
                                To = nodes[i + yh.Length],
                                Arge = rule_dash.arge,
                            });
                                }
                                if (sta < 2) break;
                            }
                        }
                        else
                        {
                            nodes[i].Next.Add(
                            new Edge
                            {
                                Word = item.Item1,
                                Pos = rule.type,
                                Kid = item.Item2,
                                To = nodes[i + item.Item1.Length],
                                Arge = rule.arge,
                            });
                        }
                    }
                }

                if (!matched)
                {
                    int j = i;

                    while (j < text.Length)
                    {
                        bool found = rules.Any(r =>
                        {
                            bool k = false;
                            foreach (var item in r.tosh(r.word))
                            {
                                k |= text[j..].StartsWith(item.Item1);
                            }
                            return k;
                        });

                        // 助詞跨ぎ対策のため、１文字の不明語が前提とする
                        // この処理をなくすと辞書により厳格になる
                        if (found && j - i is not 0 and not 1)
                            break;

                        j++;
                    }

                    nodes[i].Next.Add(
        new Edge
        {
            Word = text[i..j].ToString(),
            Pos = 品詞.不明,
            Kid = new[] { Japanese.活用形.なし },
            To = nodes[j],
            Arge = RuleArge.Null,
        });
                }
            }

            return nodes[0];
        }

        static IEnumerable<List<Edge>> EnumeratePaths(Node node, int endPos)
        {
            if (node.Position == endPos)
            {
                yield return [];
                yield break;
            }

            foreach (var edge in node.Next)
            {
                foreach (var tail in EnumeratePaths(edge.To, endPos))
                {
                    var path = new List<Edge> { edge };

                    path.AddRange(tail);

                    yield return path;
                }
            }
        }
    }

    class Node
    {
        public int Position { get; init; }

        public List<Edge> Next { get; } = [];
    }

    class Edge
    {
        public string Word { get; init; } = "";
        public 品詞 Pos { get; init; }
        public required Japanese.活用形[] Kid { get; init; }

        public required RuleArge Arge { get; init; }

        public Node To { get; init; } = null!;
    }



    static class Ex
    {
        public static List<T> CopyEx<T>(this List<T> a)
        {
            List<T> b = new List<T>(a.Count);
            foreach (var c in a)
            {
                b.Add(c);
            }
            return b;
        }

        public static string SubstEx(this string a, int size)
        {
            if (a.Length < size) return a + new string('　', size - a.Length + 1);
            else return a.Substring(0, size - 1) + "..　";
        }
    }




    [Flags]
    public enum Marker : byte
    {
        None = 0,
        Connect_Start = 0b00000001,
        Connect_End = 0b10,
        Attuch_Start = 0b00000100,
    }


    public class RuleArge
    {
        public static FrozenSet<品詞> _default = new[] { 品詞.名詞, 品詞.動詞, 品詞.形容詞, 品詞.形容動詞, 品詞.副詞, 品詞.強調詞 }.ToFrozenSet();

        public static FrozenSet<品詞>? _chat(RuleArge a, 品詞 b)
        {
            if (a.Atouch.Contains(品詞.動詞総合) && b is 品詞.動詞 or 品詞.形容動詞 or 品詞.名動詞 or 品詞.形式動詞) return a.Become;
            if (a.Atouch.Contains(b)) return a.Become;
            return null;
        }

        public static FrozenSet<品詞>? _chat_as(RuleArge a, 品詞 b)
        {
            return new[] { b }.ToFrozenSet();
        }

        public static FrozenSet<品詞>? _chat_as_ex_名詞(RuleArge a, 品詞 b)
        {
            if (b is not 品詞.名詞 and not 品詞.名動詞) return new[] { b }.ToFrozenSet();
            return null;
        }




        /// <summary>付属対象</summary>
        public required FrozenSet<品詞> Atouch { get; init; }
        /// <summary>変化対象</summary>
        public required FrozenSet<品詞> Become { get; init; }

        public required RuleArge_Chat Chat { get; init; }

        public static readonly RuleArge Null = new RuleArge()
        {
            Atouch = _default,
            Become = _default,
            Chat = _chat,
        };

        public static 品詞[] Become_Expected(品詞 a)
        {
            return a switch
            {
                品詞.名詞 => new[] { 品詞.名詞, 品詞.動詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞, 品詞.形容動詞 },
                品詞.動詞 => new[] { 品詞.名詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞 },
                品詞.形容詞 => new 品詞[] { 品詞.名詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞, 品詞.形容動詞 },
                品詞.副詞 => new 品詞[] { 品詞.名詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞, 品詞.形容動詞 },
                品詞.形容動詞 => new 品詞[] { 品詞.名詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞, 品詞.形容動詞 },
                品詞.助詞 => new 品詞[] { 品詞.名詞, 品詞.動詞, 品詞.形容詞, 品詞.副詞, 品詞.強調詞, 品詞.形容動詞 },
                _ => new 品詞[0]
            };
        }

        public static implicit operator RuleArge((品詞[] atouch, 品詞[] become) a)
        {
            return new RuleArge() { Atouch = a.Item1.ToFrozenSet(), Become = a.Item2.ToFrozenSet(), Chat = RuleArge._chat };
        }

        public static implicit operator RuleArge((品詞 atouch, 品詞 become) a)
        {
            return new RuleArge() { Atouch = new[] { a.Item1 }.ToFrozenSet(), Become = new[] { a.Item2 }.ToFrozenSet(), Chat = RuleArge._chat };
        }

        public static implicit operator RuleArge((品詞 atouch, 品詞[] become) a)
        {
            return new RuleArge() { Atouch = new[] { a.Item1 }.ToFrozenSet(), Become = a.Item2.ToFrozenSet(), Chat = RuleArge._chat };
        }

        public static implicit operator RuleArge((品詞[] atouch, 品詞 become) a)
        {
            return new RuleArge() { Atouch = a.Item1.ToFrozenSet(), Become = new[] { a.Item2 }.ToFrozenSet(), Chat = RuleArge._chat };
        }

        public static implicit operator RuleArge((FrozenSet<品詞> atouch, 品詞 become) a)
        {
            return new RuleArge() { Atouch = a.Item1, Become = new[] { a.Item2 }.ToFrozenSet(), Chat = RuleArge._chat };
        }

        public static implicit operator RuleArge(RuleArge_Chat a)
        {
            return new RuleArge() { Atouch = FrozenSet<品詞>.Empty, Become = FrozenSet<品詞>.Empty, Chat = a };
        }

        public static implicit operator RuleArge(品詞 a)
        {
            return new RuleArge() { Atouch = new[] { a }.ToFrozenSet(), Become = FrozenSet<品詞>.Empty, Chat = _chat };
        }

        public static implicit operator RuleArge(品詞[] a)
        {
            return new RuleArge() { Atouch = a.ToFrozenSet(), Become = FrozenSet<品詞>.Empty, Chat = _chat };
        }

        public static implicit operator RuleArge((品詞[] atouch, RuleArge_Chat chat) a)
        {
            return new RuleArge() { Atouch = a.atouch.ToFrozenSet(), Become = FrozenSet<品詞>.Empty, Chat = a.chat };
        }


       }


    /// <summary>文法</summary>
    public class LanguageRules
    {
        /// <summary>言語名</summary>
        public required string Name;
        /// <summary>修飾方向</summary>
        public required ModificationDirect ModificationDirect;
        /// <summary>付属方向</summary>
        public required ConnectedDirect ConnectedDirect;
        public required 接続時の活用優先 接続時の活用優先;
        public required 接続時の可用性 接続時の可用性;
    }


    public static partial class Japanese
    {
        public static LanguageRules Rule = new()
        {
            Name = "日本語（補正あり）",
            ModificationDirect = ModificationDirect.前置修飾,
            ConnectedDirect = ConnectedDirect.後置付属,
            接続時の活用優先 = 接続時の活用優先.末端活用優先,
            接続時の可用性 = 接続時の可用性.同一種類,
        };


        public enum 活用形 : byte
        {
            未然形 = 0,
            連用形,
            終止形,
            連体形,
            仮定形,
            命令形 = 5,

            不明,
            なし,
        }

        public static class 活用方法
        {
            public static wchoise なし = (a) => { return new[] { (a, (byte)活用形.なし) }; };

            public static wchoise 五段動詞活用 = (a) =>
            {
                char[][] d = a[^1] switch
                {
                    'う' => new char[6][] { new[] { 'わ', 'お' }, new[] { 'い', 'っ' }, new[] { 'う' }, new[] { 'う' }, new[] { 'え' }, new[] { 'え' } },
                    'く' => new char[6][] { new[] { 'か', 'こ' }, new[] { 'き', 'い', 'っ' }, new[] { 'く' }, new[] { 'く' }, new[] { 'け' }, new[] { 'け' } },
                    'ぐ' => new char[6][] { new[] { 'が', 'ご' }, new[] { 'ぎ', 'い' }, new[] { 'ぐ' }, new[] { 'ぐ' }, new[] { 'げ' }, new[] { 'げ' } },
                    'す' => new char[6][] { new[] { 'さ', 'そ' }, new[] { 'し' }, new[] { 'す' }, new[] { 'す' }, new[] { 'せ' }, new[] { 'せ' } },
                    'つ' => new char[6][] { new[] { 'た', 'と' }, new[] { 'ち', 'っ' }, new[] { 'つ' }, new[] { 'つ' }, new[] { 'て' }, new[] { 'て' } },
                    'ぬ' => new char[6][] { new[] { 'な', 'の' }, new[] { 'に', 'ん' }, new[] { 'ぬ' }, new[] { 'ぬ' }, new[] { 'ね' }, new[] { 'ね' } },
                    'ぶ' => new char[6][] { new[] { 'ば', 'ぼ' }, new[] { 'び', 'ん' }, new[] { 'ぶ' }, new[] { 'ぶ' }, new[] { 'べ' }, new[] { 'べ' } },
                    'む' => new char[6][] { new[] { 'ま', 'も' }, new[] { 'み', 'ん' }, new[] { 'む' }, new[] { 'む' }, new[] { 'め' }, new[] { 'め' } },
                    'る' => new char[6][] { new[] { 'ら', 'ろ' }, new[] { 'り', 'っ' }, new[] { 'る' }, new[] { 'る' }, new[] { 'れ' }, new[] { 'れ' } },
                    _ => new char[0][]
                };
                string r = a.Substring(0, a.Length - 1);
                List<(string, byte)> c = new(6);
                for (int i = 0; i < 6; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add((r + item, (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise 一段動詞活用 = (a) =>
            {
                char[][] d = new char[6][] { new[] { '\0' }, new[] { '\0' }, new[] { 'る' }, new[] { 'る' }, new[] { 'れ' }, new[] { 'ろ', 'よ' } };
                string r = a.Substring(0, a.Length - 1);
                List<(string, byte)> c = new(6);
                for (int i = 0; i < 6; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add((item is '\0' ? r : (r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise さ行変格動詞活用 = (a) =>
            {
                string[][] d = new string[6][] { new[] { "し", "せ", "さ" }, new[] { "し" }, new[] { "する" }, new[] { "する" }, new[] { "すれ" }, new[] { "しろ", "せよ" } };
                string r = a.Substring(0, a.Length - 2);
                List<(string, byte)> c = new(6);
                for (int i = 0; i < 6; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add(((r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise か行変格動詞活用 = (a) =>
            {
                string[][] d = new string[6][] { new[] { "こ" }, new[] { "き" }, new[] { "くる" }, new[] { "くる" }, new[] { "くれ" }, new[] { "こい" } };
                string r = a.Substring(0, a.Length - 2);
                List<(string, byte)> c = new(6);
                for (int i = 0; i < 6; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add(((r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise 形容詞活用 = (a) =>
            {
                string[][] d = new string[5][] { new[] { "かろ" }, new[] { "かっ", "く" }, new[] { "い" }, new[] { "い" }, new[] { "けれ" } };
                string r = a.Substring(0, a.Length - 1);
                List<(string, byte)> c = new(5);
                for (int i = 0; i < 5; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add(((r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise 形容動詞活用 = (a) =>
            {
                string[][] d = new string[5][] { new[] { "だろ" }, new[] { "だっ", "で", "に" }, new[] { "だ" }, new[] { "な" }, new[] { "なら" } };
                string r = a.Substring(0, a.Length - 1);
                List<(string, byte)> c = new(5);
                for (int i = 0; i < 5; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add(((r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };

            public static wchoise です活用 = (a) =>
            {
                return new (string, byte)[]
                {
                ("でしょ", 0),
                ("でし", 1),
                ("です", 2),
                ("です", 3)
                };
            };

            public static wchoise ます活用 = (a) =>
            {
                return new (string, byte)[]
                {
                ("ましょ", 0),("ませ", 0),
                ("まし", 1),
                ("ます", 2),
                ("ます", 3),
                ("ますれ", 4),
                ("まし", 5),("ませ", 5),
                };
            };

            public static wchoise だ活用 = (a) =>
            {
                string[][] d = new string[5][] { new[] { "だろ" }, new[] { "だっ", "で" }, new[] { "だ" }, new[] { "な" }, new[] { "なら" } };
                string r = a.Substring(0, a.Length - 1);
                List<(string, byte)> c = new(5);
                for (int i = 0; i < 5; i++)
                {
                    foreach (var item in d[i])
                    {
                        c.Add(((r + item), (byte)i));
                    }
                }
                return c.ToArray();
            };


            public static wchoise 無変化助動詞活用 = (a) =>
            {
                return new (string, byte)[]
                {
                (a, 2),
                (a, 3)
                };
            };
        }

        public static 単語[] Tokenize(品詞 a, 活用形 b)
        {
            if (a is 品詞.不明)
            {
                return new[] { new 単語(品詞.名詞), new 単語(品詞.動詞), new 単語(品詞.形容詞), new 単語(品詞.副詞), new 単語(品詞.強調詞), new 単語(品詞.名動詞) };
            }
            else if (a is 品詞.名副詞)
            {
                return new[] { new 単語(品詞.名詞), new 単語(品詞.名詞) { after = 品詞.副詞 } };
            }
            else if (a is 品詞.数詞)
            {
                return new[] { new 単語(品詞.名詞), new 単語(品詞.名動詞) };
            }
            else if (a is 品詞.名詞)
            {
                return new[] { new 単語(品詞.名詞), new 単語(品詞.名動詞) };
            }
            else if (a is 品詞.形容動詞 && b is 活用形.連用形)
            {
                return new[] { new 単語(a) { after = 品詞.副詞 }, new 単語(a) };
            }

            単語 s = new 単語(a);
            if (a is 品詞.動詞 or 品詞.助動詞 && b is 活用形.連体形) s.after = 品詞.形容詞;
            if (a is 品詞.形容動詞 && b is 活用形.連体形) s.after = 品詞.形容詞;
            return new[] { s };
        }

        public static int Tokenize_Num(品詞 a, 活用形 b)
        {
            if (a is 品詞.不明)
            {
                return 6;
            }
            else if (a is 品詞.名副詞)
            {
                return 2;
            }
            else if (a is 品詞.名詞 or 品詞.数詞)
            {
                return 2;
            }
            else if (a is 品詞.形容動詞 && b is 活用形.連用形)
            {
                return 2;
            }

            return 1;
        }

        public static wchoise_b Normalize(wchoise_a w, 品詞 g)
        {
            HashSet<byte> svv;

            if (g is 品詞.動詞 or 品詞.助動詞) svv = new() { 3 };
            else if (g is 品詞.形容動詞) svv = new() { 1, 3 };
            else svv = new() { };

            return w.GroupBy(x => (x.Item1, Key: svv.Contains(x.Item2) ? x.Item2 : (byte)0)).Select(g => (g.Key.Item1, g.Select(x => x.Item2).ToArray())).ToArray();
        }
    }



    public enum 接続時の活用優先
    {
        先頭活用優先,
        末端活用優先,
        一致活用優先,
    }

    public enum 接続時の可用性
    {
        同一形式,
        同一品詞,
        同一種類,

        format,
        type,
        kind,
    }


    public struct PutInfo
    {
        //単語
        public int 単語_start;
        public int 単語_len;//token_count
        public int 基底語_start;
        public int 基底語_len;//token_count
        public int Edge_index;
    }

    public struct 群要素
    {
        public required int self;

        public required int start;

        public required 単語 behave;

        public required int end;

        public override string ToString()
        {
            return $"[{self}<{start}-{end}<{behave}]";
        }

        public static bool operator ==(群要素? a, 群要素? b)
        {
            if (a is null) return b is null;
            return (b is not null) && (a.Value.self == b.Value.self && a.Value.start == b.Value.start && a.Value.behave == b.Value.behave && a.Value.end == b.Value.end);
        }

        public static bool operator !=(群要素? a, 群要素? b)
        {
            if (a is null) return !(b is null);
            return !((b is not null) && (a.Value.self == b.Value.self && a.Value.start == b.Value.start && a.Value.behave == b.Value.behave && a.Value.end == b.Value.end));
        }

        public override bool Equals(object? obj)
        {
            if (obj is 群要素 a) return this == a;
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(self, start, behave, end);
        }
    }

    public struct 修飾語
    {
        public 修飾語()
        {

        }

        public 品詞 behave = 品詞.不明;

        public int forin = -1;

        public override string ToString()
        {
            return $"[behave={behave.ToString()}/forin={forin}]";
        }

        public static bool operator ==(修飾語 left, 修飾語 right)
        {
            return (left.behave == right.behave && left.forin == right.forin);
        }

        public static bool operator !=(修飾語 left, 修飾語 right)
        {
            return !(left.behave == right.behave && left.forin == right.forin);
        }

        public override bool Equals(object? obj)
        {
            if (obj is 修飾語 a) return this == a;
            return false;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(behave, forin);
        }
    }

    public struct 基底語 : ICopyable<基底語>
    {
        public 基底語() { }
        public 基底語(基底語 basic)
        {
            this.target = basic.target;
            this.group = basic.group;
            this.grouped = basic.grouped;
            this._tag = basic._tag;
            this.modif = basic.modif;
            this.addition = basic.addition;
            this.isValid = basic.isValid;
        }

        public int target = -1;

        public 群要素? group = null;

        public 修飾語? modif = null;

        public 接続付属語 addition = new();

        public int grouped = -1;


        public (Marker, int) tag
        {
            get => _tag;
            set
            {
                if (value.Item1 is Marker.Connect_End)
                {
                    if (_tag.Item2 is -1) _tag = value;
                }
                else
                {
                    _tag = value;
                }
            }
        }
        
        public (Marker, int) _tag = (Marker.None, -1);


        public override string ToString()
        {
            if (isValid) return $"target={target}/group={group}/grouped={grouped}/tag={tag}/modif={modif}/addtion={addition}";
            else return "-";
        }

        public bool Compare(基底語 a)
        {
            return (this.target == a.target && this.group == a.group && this.grouped == a.grouped && this.tag == a.tag && this.modif == a.modif && this.addition == a.addition && this.isValid == a.isValid);
        }

        public 基底語 Copy()
        {
            return new 基底語()
            {
                target = this.target,
                group = this.group,
                grouped = this.grouped,
                _tag = this._tag,
                modif = modif,
                addition = this.addition,
                isValid = this.isValid,
            };
        }


        public bool isValid = true;
    }

    public struct 被修飾語 : ICopyable<被修飾語>
    {
        public 被修飾語(int worcount) 
        {
            done = new List<int>(worcount - 1);
        }

        public List<int> done;

        public override string ToString()
        {
            return $"done={done}";
        }

        public 被修飾語 Copy()
        {
            return new 被修飾語()
            {
                done = this.done.CopyEx(),
            };
        }
    }
    public struct 接続付属語
    {
        public 接続付属語() { }

        public 単語 expect = new 単語(品詞.不明);
        public int start_index = -1;
        public int end_index = -1;

        public override string ToString()
        {
            return base.ToString() + $"<expect={expect.ToString()}/start_index={start_index}/end_index={end_index}>";
        }

        public static bool operator ==(接続付属語 a, 接続付属語 b)
        {
            return (a.expect == b.expect) && (a.start_index == b.start_index) && (a.end_index == b.end_index);
        }

        public static bool operator !=(接続付属語 a, 接続付属語 b)
        {
            return !((a.expect == b.expect) && (a.start_index == b.start_index) && (a.end_index == b.end_index));
        }
    }

}
