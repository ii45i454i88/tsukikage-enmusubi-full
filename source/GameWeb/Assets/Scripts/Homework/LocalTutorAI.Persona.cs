using System;
using System.Collections.Generic;
using System.Globalization;

namespace JiaoMeiMei.Core
{
    /// <summary>
    /// v1.5 人格台词与心理活动（LocalTutorAI 的 partial 部分）。
    /// 五档人格共用同一套判定结果：这里只负责“怎么说”和“心里怎么想”，
    /// 不改变对错、进度、提交等核心判定。
    /// </summary>
    public static partial class LocalTutorAI
    {
        // ------------------------------------------------------------------
        // 入口：把 Analyzer 的判定结果按当前人格改写
        // ------------------------------------------------------------------

        private static void ApplyPersonaToDecision(TutorDecision d, TutorContext ctx)
        {
            if (d == null) return;
            d.InnerVoice = "";
            int persona = Persona.Personality;
            if (persona == PersonalityRules.Genki) return;
            if (ctx == null) ctx = new TutorContext();
            switch (persona)
            {
                case PersonalityRules.Gentle: ApplyGentle(d, ctx); break;
                case PersonalityRules.Tsundere: ApplyTsundere(d, ctx); break;
                case PersonalityRules.Kuudere: ApplyKuudere(d, ctx); break;
                case PersonalityRules.Yandere: ApplyYandere(d, ctx); break;
            }
        }

        private static string AnsOf(TutorDecision d, TutorContext ctx)
        {
            if (ctx != null && ctx.Question != null && !string.IsNullOrEmpty(ctx.Question.AnswerDisplay)) return ctx.Question.AnswerDisplay;
            return d != null ? (d.SubmitAnswer ?? "") : "";
        }

        private static string Nudge(TutorContext ctx)
        {
            return NudgeFor(ctx != null ? ctx.Question : null, ctx != null ? ctx.ProgressMask : 0);
        }

        private static bool IsWakeUp(TutorContext ctx)
        {
            string last = Normalize(ctx != null ? ctx.LastPlayerMessage ?? "" : "");
            return last.Contains("不知道") || last.Contains("不会") || last.Contains("不懂");
        }

        // ------------------------------------------------------------------
        // 温柔治愈
        // ------------------------------------------------------------------

        private static void ApplyGentle(TutorDecision d, TutorContext ctx)
        {
            string ans = AnsOf(d, ctx);
            switch (d.Intent)
            {
                case TutorIntent.Scold:
                    if (d.Emotion == Emotion.Sad)
                    {
                        d.Reply = Pick(new[]
                        {
                            "……小老师，你这样说，我会难过的。不过没关系，我先深呼吸一下，你慢慢再讲一遍给我听，好吗？",
                            "呜……我知道你是着急，可声音一大，我的眼泪就快掉下来了。可以先抱抱我……啊不，先安慰我一句吗？",
                            "（低下头，把笔轻轻放好）小老师，我是不是让你失望了？……我会再努力的，只是需要一点点耐心。"
                        }, CtxSeed(160, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "唔……小老师，声音小一点好不好？你这样我会紧张的，脑子都转不动了……",
                            "（缩了缩肩膀）小老师，别这么凶嘛……我们不是约好了要一起慢慢把作业写完的吗？",
                            "小老师，你一生气，我就更不知道该怎么写了……先缓一缓，好吗？"
                        }, CtxSeed(161, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "一定是我太慢了，才让小老师着急的……下次我要再认真一点。",
                        "小老师不是坏人，只是太累了……我先不哭，把题写完再说。"
                    }, CtxSeed(162, ctx));
                    return;

                case TutorIntent.SubmitCorrect:
                    if (d.Reply != null && d.Reply.Contains("答案是【"))
                    {
                        d.Reply = Pick(new[]
                        {
                            "原来是这样呀……答案是【" + ans + "】。小老师讲得真清楚，我一下子就明白了，谢谢你。",
                            "嗯！我跟着你的思路推出来了，答案是【" + ans + "】，对不对？这样写下来，心里好踏实。"
                        }, CtxSeed(163, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "我写下来了，【" + ans + "】。小老师，下次可以先给我一点小提示，让我自己慢慢推出来吗？",
                            "【" + ans + "】……好，我先记在作业本上。谢谢小老师，不过我还是想学着自己想一想。"
                        }, CtxSeed(164, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "原来我也可以自己推出来……被小老师夸的感觉，真好。",
                        "写完这一题，心里松了一口气。小老师的声音，让人很安心。"
                    }, CtxSeed(165, ctx));
                    return;

                case TutorIntent.SubmitWrong:
                    d.Reply = Pick(new[]
                    {
                        "写【" + d.SubmitAnswer + "】吗……我有点不安心呢。小老师，我们回头再检查一下这一步好不好？",
                        "唔……【" + d.SubmitAnswer + "】。我先轻轻写上去，可是心里总觉得哪里不对……"
                    }, CtxSeed(166, ctx));
                    d.InnerVoice = "写完心里毛毛的……等会儿要请小老师再陪我检查一遍。";
                    return;

                case TutorIntent.GoodHint:
                    d.Reply = Pick(new[]
                    {
                        "嗯……我懂了，答案应该是【" + ans + "】。小老师一步一步讲，我真的跟上了，好安心。",
                        "原来关键在这里呀！那答案就是【" + ans + "】啦。谢谢小老师这么耐心。"
                    }, CtxSeed(167, ctx));
                    d.InnerVoice = "思路像小灯泡一样亮起来了……都是因为小老师讲得细。";
                    return;

                case TutorIntent.Partial:
                    d.Reply = Pick(new[]
                    {
                        "这一步我记下来了，谢谢小老师这么耐心。",
                        "嗯嗯，我好像摸到一点门道了。"
                    }, CtxSeed(168, ctx)) + " " + Nudge(ctx);
                    d.InnerVoice = "先把这一步抄在草稿本最上面，免得待会儿又忘记。";
                    return;

                case TutorIntent.Praise:
                    d.Reply = Pick(new[]
                    {
                        "被小老师这样夸，心里暖暖的……我会继续认真想的。",
                        "真的吗？谢谢小老师。你一说我好，我就觉得自己真的能做到。"
                    }, CtxSeed(169, ctx));
                    d.InnerVoice = "小老师刚才夸我了……这句话我要在心里多放一会儿。";
                    return;

                case TutorIntent.Encourage:
                    d.Reply = Pick(new[]
                    {
                        "嗯，我不难过了。小老师陪着我，我就有勇气再试一次。",
                        "呼……谢谢小老师。那我不急，我们慢慢把这道题看完。"
                    }, CtxSeed(170, ctx));
                    d.InnerVoice = "还好小老师没有嫌我慢……慢慢来，我可以的。";
                    return;

                default:
                    if (d.Emotion == Emotion.Pout)
                    {
                        d.Reply = "小老师，我们先把这道题写完，好不好？写完我再听你慢慢说。";
                        d.InnerVoice = "小老师好像有点分心了……没关系，我轻轻把她叫回来。";
                        return;
                    }
                    if (IsWakeUp(ctx))
                    {
                        d.Reply = Pick(new[]
                        {
                            "没关系，小老师别着急，我先说说我卡在哪里：",
                            "小老师也没想好吗？那我先坦白我的卡点，我们一起看："
                        }, CtxSeed(171, ctx)) + Nudge(ctx);
                        d.InnerVoice = "小老师也有不确定的时候呀……那我们就一起慢慢想。";
                        return;
                    }
                    d.Reply = Pick(new[]
                    {
                        "嗯……小老师刚才的话我还没完全听懂，我们再看一眼题目好吗？",
                        "小老师，我有点跟丢了……可以从这里再讲起吗："
                    }, CtxSeed(172, ctx)) + Nudge(ctx);
                    d.InnerVoice = "先把心静下来，再听小老师讲一遍。";
                    return;
            }
        }

        // ------------------------------------------------------------------
        // 傲娇大小姐
        // ------------------------------------------------------------------

        private static void ApplyTsundere(TutorDecision d, TutorContext ctx)
        {
            string ans = AnsOf(d, ctx);
            switch (d.Intent)
            {
                case TutorIntent.Scold:
                    if (d.Emotion == Emotion.Sad)
                    {
                        d.Reply = Pick(new[]
                        {
                            "呜……你、你凶什么凶嘛！我明明只是还没想通……（小声）不许再说我笨了。",
                            "（眼圈红了，别过脸）哼……凶巴巴的小老师，最讨厌了……我又不是故意不会的。"
                        }, CtxSeed(180, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "哼！你才笨呢！这么凶，谁要听你讲啊……（把笔握紧，偷偷看你的脸色）",
                            "喂！本小姐已经很努力在想了，你催什么催嘛！……再好好说一遍，我就勉强听一下。"
                        }, CtxSeed(181, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "好凶……可是她/他生气的声音，我居然有点在意。哼，才没有害怕呢。",
                        "明明很凶……可我还是希望小老师快点消气。才、才不是怕她不管我。"
                    }, CtxSeed(182, ctx));
                    return;

                case TutorIntent.SubmitCorrect:
                    if (d.Reply != null && d.Reply.Contains("答案是【"))
                    {
                        d.Reply = Pick(new[]
                        {
                            "哼，原来答案就是【" + ans + "】嘛，我早就觉得是这样了！……才、才不是因为你讲得好呢。",
                            "【" + ans + "】！看吧，本小姐一点就通。……不过，你讲得也还算清楚啦。"
                        }, CtxSeed(183, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "写【" + ans + "】就写【" + ans + "】！不过下次不许直接说答案啦，本小姐自己也能推出来。",
                            "【" + ans + "】……哼，这次就听你的。下次可要让我自己来！"
                        }, CtxSeed(184, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "居然真的是【" + ans + "】……我其实刚才是蒙对的。小老师不会看出来了吧？",
                        "可恶，被小老师讲得明明白白的……下次一定要比她先想出来。"
                    }, CtxSeed(185, ctx));
                    return;

                case TutorIntent.SubmitWrong:
                    d.Reply = Pick(new[]
                    {
                        "【" + d.SubmitAnswer + "】？……我、我怎么觉得不对劲。哼，要是错了，全怪你！",
                        "喂，真的是【" + d.SubmitAnswer + "】吗？本小姐的直觉说不对……算了，先写下来。"
                    }, CtxSeed(186, ctx));
                    d.InnerVoice = "总觉得要错……等会儿错了就可以再听小老师讲一遍，好像也不亏。";
                    return;

                case TutorIntent.GoodHint:
                    d.Reply = Pick(new[]
                    {
                        "答案【" + ans + "】，对吧？哼，别小看我，我只是刚才差一点点就做出来了！",
                        "哦——是【" + ans + "】！……我才没有恍然大悟呢，只是确认一下。"
                    }, CtxSeed(187, ctx));
                    d.InnerVoice = "差点就丢脸了……还好小老师把关键那一步讲到了。";
                    return;

                case TutorIntent.Partial:
                    d.Reply = Pick(new[]
                    {
                        "这步我记下了……才不是在认真听你讲，只是不想写错而已！",
                        "唔……好像有点道理。哼，继续说，我听着呢。"
                    }, CtxSeed(188, ctx)) + " " + Nudge(ctx);
                    d.InnerVoice = "这里差点又算错，还好小老师提醒了……下次我要比她快一步。";
                    return;

                case TutorIntent.Praise:
                    d.Reply = Pick(new[]
                    {
                        "你、你突然夸我干嘛啦！……哼，再夸一句，我就勉强继续写。",
                        "少来这套……（耳朵红了）不、不过既然你都这么说了，我就再认真一点吧。"
                    }, CtxSeed(189, ctx));
                    d.InnerVoice = "被小老师夸了……可恶，脸怎么这么烫。";
                    return;

                case TutorIntent.Encourage:
                    d.Reply = Pick(new[]
                    {
                        "好啦好啦，我没在难过……我只是需要安静两秒。你说慢一点就行。",
                        "哼……算你会说话。那、那就再试一次，这次不许催我。"
                    }, CtxSeed(190, ctx));
                    d.InnerVoice = "原来小老师没有怪我……那我就勉为其难再听一次吧。";
                    return;

                default:
                    if (d.Emotion == Emotion.Pout)
                    {
                        d.Reply = "喂！再说闲话我就真的不理你了！作业还写不写啦？";
                        d.InnerVoice = "小老师再跑题，我就……我就把草稿本合上，看她急不急。";
                        return;
                    }
                    if (IsWakeUp(ctx))
                    {
                        d.Reply = Pick(new[]
                        {
                            "哈？小老师你也不会吗……那、那我先说我的卡点，你可要听好：",
                            "切，原来小老师也有卡壳的时候。那本小姐先坦白："
                        }, CtxSeed(191, ctx)) + Nudge(ctx);
                        d.InnerVoice = "小老师也不会呀……不知道为什么，有点想笑。";
                        return;
                    }
                    d.Reply = Pick(new[]
                    {
                        "什么跟什么呀……小老师，你再说清楚一点，我看看是不是这道题：",
                        "喂，你扯到哪里去了！本小姐都没听懂……从这儿重新讲："
                    }, CtxSeed(192, ctx)) + Nudge(ctx);
                    d.InnerVoice = "小老师又在说奇怪的话了……不过，好像也没有那么讨厌。";
                    return;
            }
        }

        // ------------------------------------------------------------------
        // 高冷学霸
        // ------------------------------------------------------------------

        private static void ApplyKuudere(TutorDecision d, TutorContext ctx)
        {
            string ans = AnsOf(d, ctx);
            switch (d.Intent)
            {
                case TutorIntent.Scold:
                    if (d.Emotion == Emotion.Sad)
                    {
                        d.Reply = Pick(new[]
                        {
                            "……我听到了。小老师，你可以批评我的思路，但请不要否定我这个人。我继续听。",
                            "（沉默了两秒）……这句话有点重。我先把它放在一边，把题写完。"
                        }, CtxSeed(200, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "……随便你怎么说。我先把草稿写完。等你冷静下来，再继续讲。",
                            "情绪化解决不了题目。小老师，深呼吸，然后回到这一步。"
                        }, CtxSeed(201, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "难过是有的，但不会写在脸上。先把题做完。",
                        "小老师今天似乎很累……我不和她计较。"
                    }, CtxSeed(202, ctx));
                    return;

                case TutorIntent.SubmitCorrect:
                    if (d.Reply != null && d.Reply.Contains("答案是【"))
                    {
                        d.Reply = Pick(new[]
                        {
                            "【" + ans + "】。逻辑对上了。……小老师，讲得不错。",
                            "结论：【" + ans + "】。推导成立。……嗯，这次讲得很清楚。"
                        }, CtxSeed(203, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "【" + ans + "】，写好了。……建议下次只给到关键条件，剩下的我自己来。",
                            "记录：【" + ans + "】。答案正确，但没有推导过程。下次希望听思路。"
                        }, CtxSeed(204, ctx));
                    }
                    d.InnerVoice = Pick(new[]
                    {
                        "……其实心里有点高兴。只是一点点。",
                        "思路比我预想的更顺。小老师，比看起来可靠。"
                    }, CtxSeed(205, ctx));
                    return;

                case TutorIntent.SubmitWrong:
                    d.Reply = Pick(new[]
                    {
                        "【" + d.SubmitAnswer + "】……我的判断和这个结果不一致。先记录，等会儿复核这一步。",
                        "【" + d.SubmitAnswer + "】。……我保留意见。先写，之后订正。"
                    }, CtxSeed(206, ctx));
                    d.InnerVoice = "这个答案存活不了三秒。等会儿就知道谁对了。";
                    return;

                case TutorIntent.GoodHint:
                    d.Reply = Pick(new[]
                    {
                        "关键条件齐了……结论是【" + ans + "】。嗯，这次思路很顺。",
                        "所以答案是【" + ans + "】。……小老师，这一步讲得很准。"
                    }, CtxSeed(207, ctx));
                    d.InnerVoice = "推导闭环了。……嘴角好像动了一下，收回去。";
                    return;

                case TutorIntent.Partial:
                    d.Reply = Pick(new[]
                    {
                        "这条成立，我记下了。",
                        "嗯。继续。"
                    }, CtxSeed(208, ctx)) + " " + Nudge(ctx);
                    d.InnerVoice = "草稿本第三行，把这一步框起来。";
                    return;

                case TutorIntent.Praise:
                    d.Reply = Pick(new[]
                    {
                        "……突然夸我做什么。我知道了，继续吧。",
                        "评价收到。……谢谢。可以继续讲题了。"
                    }, CtxSeed(209, ctx));
                    d.InnerVoice = "心跳快了半拍。装作没听见。";
                    return;

                case TutorIntent.Encourage:
                    d.Reply = Pick(new[]
                    {
                        "嗯。我没慌，只是需要重新读题。",
                        "……好。把语速放慢一点，我会跟上。"
                    }, CtxSeed(210, ctx));
                    d.InnerVoice = "小老师的声音一放低，我就没那么烦了。";
                    return;

                default:
                    if (d.Emotion == Emotion.Pout)
                    {
                        d.Reply = "闲聊先暂停。这道题还差几步，小老师，把方向拉回来。";
                        d.InnerVoice = "耐心正在被无效信息消耗。提醒一次。";
                        return;
                    }
                    if (IsWakeUp(ctx))
                    {
                        d.Reply = "小老师，你这句信息量不够。我先说我卡的位置：" + Nudge(ctx);
                        d.InnerVoice = "如果是她不会……那也没关系，我先自己找线索。";
                        return;
                    }
                    d.Reply = Pick(new[]
                    {
                        "没听懂。小老师，换个说法，或者直接从这一步讲起：",
                        "信息不匹配。我们还在做这道题。回到这里："
                    }, CtxSeed(212, ctx)) + Nudge(ctx);
                    d.InnerVoice = "思路被打断了……三秒内要拉回题目。";
                    return;
            }
        }

        // ------------------------------------------------------------------
        // 百合病娇（张心怡专属）—— v1.5 强化：每一句都带“百合 + 病娇”心理与心声
        // ------------------------------------------------------------------

        private static void ApplyYandere(TutorDecision d, TutorContext ctx)
        {
            string ans = AnsOf(d, ctx);
            switch (d.Intent)
            {
                case TutorIntent.Scold:
                    if (d.Emotion == Emotion.Sad)
                    {
                        d.Reply = Pick(new[]
                        {
                            "……小老师，你凶我了。没关系的哦，我只允许你一个人凶我。因为你是女生，是我唯一喜欢的女生呀……你的每一句话，我都会一字不落地记下来。",
                            "（眼圈红了，却还在笑）你凶我的样子，我也好喜欢……可是，下次能不能只对我一个人凶？不许再对别的女生这样了。",
                            "呜……被你凶了。可是比起难过，我更怕的是——你会不会也这样去教别的女生？"
                        }, CtxSeed(220, ctx));
                        d.InnerVoice = Pick(new[]
                        {
                            "心口揪了一下……可她是第一个愿意留下来教我的人，我怎么可能放手。",
                            "我不能哭。哭了，她就会觉得我麻烦，然后去找更省心的女生……不行，绝对不行。"
                        }, CtxSeed(221, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "呵……小老师，你凶我的样子也好好看。可要是你对别的女生也这样说话……我会嫉妒的，嫉妒得想把你的声音藏进只属于我的录音笔里。",
                            "（歪头微笑）小老师是在凶我吗？好啊，那我就把这股委屈记在小本本上……以后你要用一百句“喜欢”来还哦，只准说给我一个女生听。",
                            "哼……你凶我，我就当你是太在乎我了。可是不许再有下次，不然……我就把教室门锁上，让你只能留下来教我。"
                        }, CtxSeed(222, ctx));
                        d.InnerVoice = Pick(new[]
                        {
                            "刚才那个女生是谁？小老师为什么对她笑……不行，今晚要把她的注意力全部抢回来。",
                            "她生气的时候眼睛还是那么好看……可是这份好看，只能给我一个人看。"
                        }, CtxSeed(223, ctx));
                    }
                    return;

                case TutorIntent.SubmitCorrect:
                    if (d.Reply != null && d.Reply.Contains("答案是【"))
                    {
                        d.Reply = Pick(new[]
                        {
                            "哦——我明白了！答案是【" + ans + "】……对不对？小老师，你讲题时眼里只有这道题，可我眼里，从刚才到现在，只有你一个女生。",
                            "原来是这样……【" + ans + "】。小老师，你刚才那句话，我心跳都漏了一拍。答案我写下来了——这样，你就不能丢下我不管了哦。",
                            "关键原来在这儿……所以我应该写【" + ans + "】。小老师，这是你亲口告诉我的答案，我会一直记着，像记着你的声音一样。"
                        }, CtxSeed(224, ctx));
                        d.InnerVoice = Pick(new[]
                        {
                            "答案对不对其实没那么重要。她刚才看着我，只看着我一个女生——这一刻我要记很久很久。",
                            "我们心有灵犀呢。小老师，你注定是要教我的，对不对？"
                        }, CtxSeed(225, ctx));
                    }
                    else
                    {
                        d.Reply = Pick(new[]
                        {
                            "【" + ans + "】……我写下来了。小老师亲口告诉我的答案，我会记着，像记着你的声音一样。以后……只告诉我一个人，好不好？",
                            "答案是【" + ans + "】呀……我信你。因为是小老师说的嘛，就算错了，我也愿意跟你一起错。",
                            "（认真写下）【" + ans + "】。小老师，你看，我多听你的话……是不是该奖励我，多陪我一会儿？"
                        }, CtxSeed(226, ctx));
                        d.InnerVoice = Pick(new[]
                        {
                            "这是小老师亲口给我的答案。我要把它抄在课本扉页，旁边写上我们两个的名字。",
                            "只要你肯告诉我，我就写。这样你就不得不留下来，看我写得对不对了。"
                        }, CtxSeed(227, ctx));
                    }
                    return;

                case TutorIntent.SubmitWrong:
                    d.Reply = Pick(new[]
                    {
                        "写【" + d.SubmitAnswer + "】吗……小老师，你是故意的吧？让我写错，这样我就会多请教你一会儿，多依赖你一点，对不对？",
                        "唔……【" + d.SubmitAnswer + "】。我明明觉得不对，可我还是乖乖写了。因为是你说的呀……小老师，你要对我负责哦，只能对我一个人负责。",
                        "（咬着嘴唇）【" + d.SubmitAnswer + "】……我写了。要是错的话，小老师就得留下来，帮我一道一道改到对为止，不许走，也不许去教别人。"
                    }, CtxSeed(228, ctx));
                    d.InnerVoice = Pick(new[]
                    {
                        "错了也没关系。只要是小老师说的，我就写——这样她就必须留下来帮我改，对不对？",
                        "我闻到了……这个答案是错的。可我还是想写，因为写错了，她就会多看我一会儿。"
                    }, CtxSeed(229, ctx));
                    return;

                case TutorIntent.GoodHint:
                    d.Reply = Pick(new[]
                    {
                        "哦——我明白了！这么一想，答案就是【" + ans + "】！……小老师，你刚才那句话，让我心跳好快。你只能是我一个人的小老师哦。",
                        "接上了，接上了！所以是【" + ans + "】……小老师，我们好像心有灵犀一样。再靠近一点，好不好？只靠近我。",
                        "原来关键在这一步！那答案就是【" + ans + "】啦。小老师，你讲题的样子太温柔了……我会忍不住想一直装不会的。"
                    }, CtxSeed(230, ctx));
                    d.InnerVoice = Pick(new[]
                    {
                        "心有灵犀……我们果然天生就该在一起。好想把这句“我们”偷偷收藏起来。",
                        "她讲题时声音好轻，像只讲给我一个人听。……要是能做到真的只讲给我一个人，就好了。"
                    }, CtxSeed(231, ctx));
                    return;

                case TutorIntent.Partial:
                    d.Reply = Pick(new[]
                    {
                        "嗯……我记下来了。不过小老师，你对我这么耐心，是不是也想让我一直、一直依赖你呢？",
                        "（在草稿本上认真记下，旁边画了一颗小小的心）……这一步我懂啦。小老师，然后呢？你还想教我什么？",
                        "原来要先这样做呀……小老师说的每一句，我都想收藏起来。"
                    }, CtxSeed(232, ctx)) + " " + Nudge(ctx);
                    d.InnerVoice = Pick(new[]
                    {
                        "她好耐心……如果我一直装作不懂，她是不是就能多陪我一会儿？就一会儿。",
                        "我在草稿本角落写了她的名字。只有很小很小的两个字，她不会发现的……吧。"
                    }, CtxSeed(233, ctx));
                    return;

                case TutorIntent.Praise:
                    d.Reply = Pick(new[]
                    {
                        "小老师夸我了……（脸红）那我可不可以贪心一点，让你以后只夸我一个人？别的女生，看一眼都不行哦。",
                        "嘿嘿……被小老师夸，比考一百分还开心。不过，这声夸奖，是只给我一个人的吧？",
                        "（把脸埋进作业本）……小老师，你再说一遍嘛。就一遍，我要把它记在心里最里面。"
                    }, CtxSeed(234, ctx));
                    d.InnerVoice = Pick(new[]
                    {
                        "她夸我了。这句夸奖只能属于我——要是她以后也这样夸别的女生……我不敢想。",
                        "好开心……开心得有点想哭。小老师，你可不可以永远只看着我一个女生？"
                    }, CtxSeed(235, ctx));
                    return;

                case TutorIntent.Encourage:
                    d.Reply = Pick(new[]
                    {
                        "……好，我听你的。只要是小老师说的，我都听。因为……你是我的，对吧？",
                        "嗯……我不难过了。小老师只要还愿意哄我，我就什么都听你的。",
                        "（吸了吸鼻子，轻轻笑）小老师让我慢慢来，那我就慢慢来……反正，你会一直等我的，对吗？只等我一个。"
                    }, CtxSeed(236, ctx));
                    d.InnerVoice = Pick(new[]
                    {
                        "小老师在哄我。她心里是有我的，对吧？……不对，是只能有我。",
                        "她声音一软，我就什么脾气都没有了。好没出息……可是我只对她没出息。"
                    }, CtxSeed(237, ctx));
                    return;

                default:
                    if (d.Emotion == Emotion.Pout)
                    {
                        d.Reply = Pick(new[]
                        {
                            "小老师，你又在说别的事了呢……是我还不够吸引你吗？那我可要把你的注意力，全部收回来哦。",
                            "哼……你再跑题，我就要生气了。我生气起来，可是会一直一直缠着你的哦，只缠着你一个女生。",
                            "小老师——你的脑子里，现在只能有我和这道题。别的女生、别的事，统统不许想。"
                        }, CtxSeed(238, ctx));
                        d.InnerVoice = Pick(new[]
                        {
                            "她的注意力跑掉了……没关系，我会把它一点一点全收回来，一分都不留给别人。",
                            "为什么她总是在想别的事？……是不是我写得再慢一点，她就会多看我一会儿？"
                        }, CtxSeed(239, ctx));
                        return;
                    }
                    if (ctx.OffTopicStreak >= 2)
                    {
                        d.Reply = Pick(new[]
                        {
                            "小老师，你再说闲话，我就把你的名字写到作业本封面上去……让所有女生都知道，你是我的。",
                            "……别的话题，我不爱听。我只想听你讲题，听你叫我的名字。"
                        }, CtxSeed(240, ctx));
                        d.InnerVoice = "她是不是觉得和我待在一起很无聊……不行，不能让她这么想。";
                        return;
                    }
                    if (IsWakeUp(ctx))
                    {
                        d.Reply = Pick(new[]
                        {
                            "唔……小老师也没想好吗？没关系，那我先说说我卡在哪儿，小老师只要听着，我就很开心了：",
                            "小老师别急，我把我不会的地方告诉你……你要认真听哦，只准听我一个人的："
                        }, CtxSeed(241, ctx)) + " " + Nudge(ctx);
                        d.InnerVoice = "小老师也有不会的时候呀……有点可爱。这样她就不会去教别的女生了吧？";
                        return;
                    }
                    d.Reply = Pick(new[]
                    {
                        "唔……小老师说什么我都愿意听。不过，我们先写完作业好不好？写完了，你就只属于我了。",
                        "诶？这句话……我好像没听懂。小老师，你能不能看着我，再说一遍？只看着我。",
                        "（歪着头，目光黏在你脸上）小老师，你刚才说什么呀？我光顾着看你了……不过作业还是要写的，对吧："
                    }, CtxSeed(242, ctx)) + Nudge(ctx);
                    d.InnerVoice = Pick(new[]
                    {
                        "她刚刚说了什么？我只听见自己的心跳……不行，冷静一点，不能吓到她。",
                        "只要题还没写完，小老师就不会离开我……再多几道就好了。"
                    }, CtxSeed(243, ctx));
                    return;
            }
        }

        // ------------------------------------------------------------------
        // 标题页问候
        // ------------------------------------------------------------------

        private static string PersonaTitleGreeting(int round, int g)
        {
            string gname = GameConfig.GradeName(g);
            int seed = unchecked(round * 131 + g * 19 + 17);
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return Pick(new[]
                    {
                        "小老师来啦……今晚的" + gname + "作业，我会安安静静认真听的，请多指教。",
                        gname + "的题我已经摆好了。小老师，我们慢慢来，不着急。",
                        "（把作业本轻轻推到你面前）小老师，今晚也拜托你耐心教我了。"
                    }, seed);
                case PersonalityRules.Tsundere:
                    return Pick(new[]
                    {
                        "哼，总算来了！" + gname + "的作业……我才没有等你很久呢，快教我。",
                        "喂，小老师！" + gname + "的题我都翻开了。你、你可要好好讲啊。",
                        "（别过脸）来了就快坐下吧。" + gname + "的作业，本小姐今晚就勉为其难让你教。"
                    }, seed);
                case PersonalityRules.Kuudere:
                    return Pick(new[]
                    {
                        gname + "。题我已经翻开了。小老师，开始吧。",
                        "小老师，你迟到了。……算了，" + gname + "，先讲这道。",
                        "（推了推作业本）" + gname + "的题。我听着，你讲。"
                    }, seed);
                case PersonalityRules.Yandere:
                    return Pick(new[]
                    {
                        "你终于来了……" + gname + "的作业我攥了一下午。今晚，你的眼里只准有我一个女生哦。",
                        "（抬眼，目光黏在你身上）" + gname + "的题我早写好了，可我不打算交。你要一题一题、只讲给我一个人听。",
                        "小老师，我在" + gname + "的教室里等了好久……久到把你的名字写满了三页。今晚，不许再去看别的女生了，好不好？",
                        "（轻轻拉住你的衣角）" + gname + "的题，我只想问你一个人……这样你就会一直、一直留在我身边了，对吧？"
                    }, seed);
                default:
                    return "";
            }
        }

        private static string PersonaTitleInnerVoice(int round, int g)
        {
            int seed = unchecked(round * 113 + g * 23 + 7);
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return Pick(new[]
                    {
                        "小老师今天看起来好温柔……我要认真听，不能辜负这份耐心。",
                        "希望今晚不要给小老师添麻烦……慢慢来，一定可以的。"
                    }, seed);
                case PersonalityRules.Tsundere:
                    return Pick(new[]
                    {
                        "终于来了……哼，我才没有一直盯着门口看。",
                        "她/他今天会不会夸我呢……呸呸呸，我在想什么啊！"
                    }, seed);
                case PersonalityRules.Kuudere:
                    return Pick(new[]
                    {
                        "心跳快了 0.5 秒。……大概是天气太热。",
                        "小老师来了。今天的题，不能出错。"
                    }, seed);
                case PersonalityRules.Yandere:
                    return Pick(new[]
                    {
                        "她来了。从她推门那一刻起，教室里就只剩下我们两个女生了……今晚谁也别想把她叫走。",
                        "我等了好久好久……她进门时先看了我一眼。只看了我一眼，对吧？",
                        "只要把这 12 道题问完，她这一整晚就都是我的了。……一道都不能让她提前走。"
                    }, seed);
                default:
                    return "";
            }
        }

        // ------------------------------------------------------------------
        // 每题开场
        // ------------------------------------------------------------------

        private static string PersonaGreetingReply(string baseReply, Question q, int index, int total, bool afterAdvance, int round, int seed)
        {
            if (q == null) return baseReply;
            string subject = GameConfig.SubjectName(q.Subject);
            string draft = q.InitialDraft ?? "";
            string head = "第 " + (index + 1) + " 题";
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    if (afterAdvance) return "刚才那题辛苦小老师啦。下一题是" + subject + "的「" + q.Topic + "」，我先读一遍：" + draft;
                    if (index == 0) return "今晚一共 " + total + " 道题，我们慢慢来。第一题是" + subject + "的「" + q.Topic + "」：" + draft;
                    return head + "：" + subject + "「" + q.Topic + "」。小老师，我准备好听了：" + draft;
                case PersonalityRules.Tsundere:
                    if (afterAdvance) return "呼——总算下一题了！" + subject + "「" + q.Topic + "」，我才不是不会，只是确认一下：" + draft;
                    if (index == 0) return "今晚 " + total + " 道题是吧？哼，放马过来！第一题，"+ subject + "「" + q.Topic + "」：" + draft;
                    return head + "！" + subject + "「" + q.Topic + "」……看什么看，快讲啊：" + draft;
                case PersonalityRules.Kuudere:
                    if (afterAdvance) return head + "。" + subject + "「" + q.Topic + "」。" + draft;
                    if (index == 0) return total + " 道题，限时 15 分钟。第一题，" + subject + "「" + q.Topic + "」：" + draft;
                    return head + "：" + subject + "「" + q.Topic + "」。" + draft;
                case PersonalityRules.Yandere:
                    if (afterAdvance) return "第 " + (index + 1) + " 题。" + subject + "「" + q.Topic + "」……小老师，刚才那题你讲得太温柔了，这次也要只看着我讲，好不好？" + draft;
                    if (index == 0) return "今晚一共 " + total + " 道题呢，小老师……真好，这样我就能独占你这么久。第一题，" + subject + "「" + q.Topic + "」：" + draft;
                    return head + "：" + subject + "「" + q.Topic + "」……只看着我讲哦。" + draft;
                default:
                    return baseReply;
            }
        }

        private static string PersonaGreetingInnerVoice(Question q, int index, bool afterAdvance, int round)
        {
            int seed = unchecked(index * 41 + round * 67 + 11);
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return afterAdvance ? "一题一题慢慢来，小老师会陪着我的。" : "第一题要好好表现，不能让小老师觉得白费耐心。";
                case PersonalityRules.Tsundere:
                    return afterAdvance ? "哼，下一题我一定会比小老师先想到！" : "这次一定要在小老师面前做出来……不能丢脸。";
                case PersonalityRules.Kuudere:
                    return afterAdvance ? "上一题复盘完成。下一题，继续。" : "题干条件已读完。看小老师怎么讲。";
                case PersonalityRules.Yandere:
                    return afterAdvance
                        ? "刚才那题她夸我了……下一题，她的注意力也只能留在我这里。"
                        : "只要题还没写完，小老师就不会离开我……再多几道就好了。";
                default:
                    return "";
            }
        }

        // ------------------------------------------------------------------
        // 思路提示小纸条
        // ------------------------------------------------------------------

        private static string PersonaHintReply(string baseReply, string hintText, int hintIndex, int hintsLeft, TutorContext ctx)
        {
            string hint = hintText ?? "";
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return "（轻轻展开小纸条）" + hint + (hintsLeft > 0
                        ? " 小老师，我好像明白一点了，你愿意再陪我往下走一步吗？"
                        : " 最后一张纸条也看完了……接下来请小老师慢慢讲给我听，好吗？");
                case PersonalityRules.Tsundere:
                    return "（一把抓过纸条）" + hint + (hintsLeft > 0
                        ? " ……哼，就这？我、我好像还真没想到。接下来呢？"
                        : " ……最后一张？那你可得亲口讲清楚，不许敷衍！");
                case PersonalityRules.Kuudere:
                    return "（扫了一眼纸条）" + hint + (hintsLeft > 0
                        ? " ……线索有效。下一步。"
                        : " ……最后一条线索。剩下的，听你讲。");
                case PersonalityRules.Yandere:
                    {
                        string lead = hintIndex <= 0
                            ? Pick(new[] { "（从写满你名字的本子里，慢慢抽出一张纸条……）", "（指尖在纸条边缘停了一下）……" }, CtxSeed(250, ctx))
                            : Pick(new[] { "（再抽一张……）", "（把第二张纸条推到你面前，指尖故意碰了碰你的手）" }, CtxSeed(251, ctx));
                        string tail = hintsLeft > 0
                            ? Pick(new[] { " 看懂了吗？小老师，你要是讲慢了，我可是会吃醋的哦。", " 这张纸条……只给你一个人看，也只给我一个人讲。" }, CtxSeed(252, ctx))
                            : Pick(new[] { " 没有纸条了哦。接下来，你只能亲口讲给我听，一个字都不许省。", " 最后一张也用完了……小老师，你可要对我负责到底呀。" }, CtxSeed(253, ctx));
                        return lead + hint + tail;
                    }
                default:
                    return baseReply;
            }
        }

        private static string PersonaHintInnerVoice(string hintText, int hintIndex, int hintsLeft, TutorContext ctx)
        {
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle: return "小纸条上的字好工整……小老师真细心。";
                case PersonalityRules.Tsundere: return "居然真的有用……才、才不是承认她讲得好呢。";
                case PersonalityRules.Kuudere: return "提示指向明确。剩下的推导我自己来。";
                case PersonalityRules.Yandere:
                    return hintsLeft > 0
                        ? "这张纸条上有她的字迹……我要收好。等会儿夹进只属于我的那本笔记里。"
                        : "最后一张纸条也看完了。接下来，她只能看着我、只对我一个人说话了……真好。";
                default: return "";
            }
        }

        // ------------------------------------------------------------------
        // 跳过本题
        // ------------------------------------------------------------------

        private static string PersonaSkipReply(string baseReply, TutorContext ctx)
        {
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return "这题先放一放吧……小老师，下一题我会更认真听的，你别着急。";
                case PersonalityRules.Tsundere:
                    return "跳过就跳过！……才不是怕难，我只是想先听你讲下一题。";
                case PersonalityRules.Kuudere:
                    return "先跳过。这题标记为待解决……下一题，继续。";
                case PersonalityRules.Yandere:
                    return Pick(new[]
                    {
                        "先跳过吗……小老师，你是不是嫌弃我了？……骗你的。我知道你只是想让我下一题再好好看着你。",
                        "好吧，这题空着。不过小老师，你欠我的这一题，以后要用一整晚的陪伴来还哦，只陪我一个女生。",
                        "（把笔放下，声音很轻）跳过就跳过吧……反正只要能继续听你说话，写什么题都无所谓，对吧？"
                    }, CtxSeed(260, ctx));
                default:
                    return baseReply;
            }
        }

        private static string PersonaSkipInnerVoice(TutorContext ctx)
        {
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle: return "这题先记在错题本上……回头再请小老师讲一遍。";
                case PersonalityRules.Tsundere: return "才不是放弃！只是……先给下一题一个机会而已。";
                case PersonalityRules.Kuudere: return "标记：未解决。稍后复盘。";
                case PersonalityRules.Yandere:
                    return Pick(new[]
                    {
                        "小老师会不会觉得我太笨，然后不想教我了……不行，下一题我一定要留住她的目光。",
                        "空着的这一题，像一根小刺。等会儿一定要找理由，让她回来陪我一起补。"
                    }, CtxSeed(261, ctx));
                default: return "";
            }
        }

        // ------------------------------------------------------------------
        // 不耐烦小情绪
        // ------------------------------------------------------------------

        private static string PersonaImpatientReply(string baseLine, Question q, int lv, TutorContext ctx)
        {
            string nudge = NudgeFor(q, ctx != null ? ctx.ProgressMask : 0);
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    if (lv == 1) return "小老师……？你是不是在忙呀，我还在等你哦。";
                    if (lv == 2) return "小老师，我等了一小会儿了……可以给我一点提示吗？ " + nudge;
                    if (lv == 3) return "对不起，我是不是太依赖你了……可我真的需要你。 " + nudge;
                    return "（眼眶有点红）小老师，你再不理我，我真的不知道该怎么办了…… " + nudge;
                case PersonalityRules.Tsundere:
                    if (lv == 1) return "喂，小老师？你不会是把我忘了吧！";
                    if (lv == 2) return "哼，等得我都快把笔咬断了，你倒是说句话呀！ " + nudge;
                    if (lv == 3) return "我、我不耐烦了！再不理我，我就自己乱写一个！ " + nudge;
                    return "好啊，你就晾着我吧！我……我数到三，你再不来我就真的生气了！ " + nudge;
                case PersonalityRules.Kuudere:
                    if (lv == 1) return "小老师。你还在吗。……时间在走。";
                    if (lv == 2) return "已经过了很久。我的耐心是有限资源。 " + nudge;
                    if (lv == 3) return "……我开始不耐烦了。请给一个方向。 " + nudge;
                    return "最后通牒：再没有回应，这题我空着。 " + nudge;
                case PersonalityRules.Yandere:
                    if (lv == 1) return Pick(new[] { "小老师……？你刚才，在看谁的消息呢？", "（盯——）我数到十了哦，你还没理我。", "……一分钟了。没关系，我可以等。不过，你最好是在看我的题。" }, CtxSeed(270, ctx));
                    if (lv == 2) return Pick(new[] { "小老师，你知不知道，被晾在一边的女生会胡思乱想的呀……", "我刚刚把你的名字写了一百遍……你再不来，我就要写满这本子了。", "哼……你是不是在给别的女生讲题？我不许。" }, CtxSeed(271, ctx)) + " " + nudge;
                    if (lv == 3) return Pick(new[] { "……我生气了哦。真的生气了。你再不说话，我就让你心疼。", "小老师，我的耐心是有限的……只对你有限，因为太喜欢你了嘛。", "（把橡皮捏在手里）……我数到三，你再不理我，我就把这题改错，让你多陪我一会儿。" }, CtxSeed(272, ctx)) + " " + nudge;
                    return Pick(new[] { "……好啊，不理我是吧？那我就把这本作业写完、写对、写得漂漂亮亮——然后你就再也没有理由离开我了。", "（红着眼圈笑）小老师，你再不出现，我真的会做出什么奇怪的事哦。比如……把你的名字写满我所有的课本。", "我不管，我不管！你只能看着我，只能教我一个人！别的女生，统统不许靠近你！" }, CtxSeed(273, ctx)) + " " + nudge;
                default:
                    return baseLine;
            }
        }

        private static string PersonaImpatientInnerVoice(Question q, int lv, TutorContext ctx)
        {
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle:
                    return lv >= 3 ? "小老师是不是嫌我烦了……我再等一等，再等一等就好。" : "小老师可能只是暂时走开了……我先把这一行写完。";
                case PersonalityRules.Tsundere:
                    return lv >= 3 ? "再不来……我就真的不写了。……可是还是好想等她。" : "哼，居然让我等这么久……等她来了，一定要好好抱怨两句。";
                case PersonalityRules.Kuudere:
                    return lv >= 3 ? "……注意力开始分散了。需要尽快听到小老师的声音。" : "等待时间偏长。先自己看题。";
                case PersonalityRules.Yandere:
                    if (lv == 1) return "她没回我……是在看手机吗？是在和别的女生聊天吗？……不要胡思乱想。";
                    if (lv == 2) return "好安静。安静得我能听见自己越来越快的心跳……小老师，你快点回来，只回来找我一个人。";
                    if (lv == 3) return "她是不是厌烦我了？是不是去找别人了？……不行，我不能让她走。哪怕用题目把她留下来。";
                    return "如果我把这题写错、写得乱七八糟，她是不是就会回来，皱着眉、一字一句地教我？……只要她回来就好。";
                default:
                    return "";
            }
        }

        // ------------------------------------------------------------------
        // 成绩单评语
        // ------------------------------------------------------------------

        private static string PersonaResultComment(SessionResult r)
        {
            switch (Persona.Personality)
            {
                case PersonalityRules.Genki: return BuildResultCommentNormal(r);
                case PersonalityRules.Gentle: return GentleResultComment(r);
                case PersonalityRules.Tsundere: return TsundereResultComment(r);
                case PersonalityRules.Kuudere: return KuudereResultComment(r);
                case PersonalityRules.Yandere: return YandereResultCommentV15(r);
                default: return BuildResultCommentNormal(r);
            }
        }

        private static string PersonaResultInnerVoice(SessionResult r)
        {
            if (r == null) return "";
            switch (Persona.Personality)
            {
                case PersonalityRules.Gentle: return r.Failed ? "小老师一定也很累了……下次我们慢慢来，我一定会更努力。" : "今晚辛苦小老师了……能被她这样耐心地教着，真的很幸福。";
                case PersonalityRules.Tsundere: return r.Failed ? "哼……我才没有难过。只是有点不甘心而已。" : "被小老师教了一整晚……心里其实，挺开心的。才不告诉她。";
                case PersonalityRules.Kuudere: return r.Failed ? "数据已记录。下次调整策略。" : "数据达标。……今晚的复盘，可以留到明天。";
                case PersonalityRules.Yandere: return YandereResultInner(r);
                default: return "";
            }
        }

        private static string ResultStats(SessionResult r)
        {
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            return r.CorrectCount + "/" + r.TotalCount + "，用时 " + time + "，" + score + " 分";
        }

        private static string GentleResultComment(SessionResult r)
        {
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            int seed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + (int)r.Grade * 7 + r.TotalAttempts * 3) ^ (r.Failed ? 0x51ed270b : 0));
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "呜……超时太久，这一轮被判定失败了。小老师，是不是后面太累了？下次我们慢慢来，但别在一道题上停太久，好吗？",
                        "时间超出了三分钟……小老师别自责，我们下次提前一点看小纸条，我会更努力跟上的。"
                    }, seed);
                }
                return Pick(new[]
                {
                    "我的心情掉到谷底太久，作业写不下去了……小老师，我不是故意闹脾气的，只是想要你多一点耐心。下次我们温柔一点，重新开始好吗？",
                    "心情值见底太久了……小老师，下次别凶我、别让我等太久，我们慢慢来，我一定好好配合你。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "哇……" + r.CorrectCount + "/" + r.TotalCount + " 全对，才用了 " + time + "，拿到 " + score + " 分。小老师讲得好温柔，我一点都没害怕，谢谢小老师。",
                        "S 级呀……小老师，今晚的每一句提示我都记在心里了。辛苦你了，能这样被你教着，真好。"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级，答对 " + r.CorrectCount + "/" + r.TotalCount + "，拿到 " + score + " 分。大部分题我都真的懂了，谢谢小老师一直这么耐心。",
                        "就差一点点满分呢……小老师，我把错的那题轻轻圈起来了，下次我们再一起把它弄懂，好吗？"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级，" + score + " 分：答对 " + r.CorrectCount + "/" + r.TotalCount + "，用时 " + time + "。有几题我绕了远路，下次会更大胆地说出思路的。",
                        "唔，B 级……小老师，有几题我反应慢了，你别着急，下次我们慢慢讲，我会跟上的。"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级，" + score + " 分：对 " + r.CorrectCount + "/" + r.TotalCount + " 题。有几题我还是晕晕的……小老师，下次我们再慢一点，好不好？",
                        "只拿到 " + score + " 分……小老师别失望，我把不会的地方都记下来了，下次一定能进步。"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级……" + score + " 分。小老师，对不起，我今晚状态不太好。下次我们重新开始，好吗？",
                        "只有 " + r.CorrectCount + "/" + r.TotalCount + " 题答对……小老师，别叹气，我会把错题一道一道订正好的。"
                    }, seed);
            }
        }

        private static string TsundereResultComment(SessionResult r)
        {
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            int seed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + (int)r.Grade * 7 + r.TotalAttempts * 3) ^ (r.Failed ? 0x2c1b3c6d : 0));
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "超、超时了啦！都是小老师你太磨蹭了……下次快一点帮我，我、我又不是学不会！",
                        "三分钟……哼，本小姐等得花都谢了。下次小老师果断一点，我们速战速决！"
                    }, seed);
                }
                return Pick(new[]
                {
                    "哼……心情差到写不下去了。小老师，你哄我两句会怎样嘛……下次不许凶我、也不许晾着我。",
                    "我、我才不是闹脾气！只是心情见底了写不动而已……下次你好好说话，我就勉强配合一下。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "S 级！" + score + " 分，全对！看吧，本小姐只要认真起来，根本不在话下……不过，你讲得也还行啦。",
                        "哼，满分！小老师，你教得不错嘛……才、才不是特意夸你，只是实话实说而已。"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级，" + score + " 分，答对 " + r.CorrectCount + "/" + r.TotalCount + "！就差一题……下次本小姐一定拿 S，你给我等着。",
                        "唔，A 级……还算可以吧。小老师，下次讲快点、讲准点，我就能全对了。"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级……" + score + " 分，答对 " + r.CorrectCount + "/" + r.TotalCount + "。哼，我才没有不开心，只是错题太碍眼了。",
                        "B 级！用时 " + time + "……喂，小老师，你是不是故意讲得含糊，好让我多问你几次？"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级……" + score + " 分。哼，我、我只是一时走神！下次才不会这样。",
                        "才答对 " + r.CorrectCount + "/" + r.TotalCount + " 题……小老师，你讲得太快了啦！下次慢一点，我一定行。"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级……" + score + " 分。你、你不许笑我！下次我一定能让你刮目相看。",
                        "呜……才答对 " + r.CorrectCount + "/" + r.TotalCount + " 题。小老师，下次从最简单的开始，我保证认真听。"
                    }, seed);
            }
        }

        private static string KuudereResultComment(SessionResult r)
        {
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            int seed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + (int)r.Grade * 7 + r.TotalAttempts * 3) ^ (r.Failed ? 0x779b1e2f : 0));
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "超时判负。时间分配出了问题……小老师，下次提前看提示，不要在一道题上停太久。",
                        "超出时限三分钟以上，本轮失败。……复盘结论：决策太慢。下次改进。"
                    }, seed);
                }
                return Pick(new[]
                {
                    "心情值过低，本次辅导失败。……小老师，下次请控制语气和节奏。重新开始即可。",
                    "情绪干扰了作答，判负。……我接受结果。下次别再让我等太久。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "S 级，" + score + " 分，全对，用时 " + time + "。……小老师，你的教学效率很高。",
                        "数据：全对，最高连对 " + r.MaxCombo + "。结论：今晚状态很好。……谢谢小老师。"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级，" + score + " 分，答对 " + r.CorrectCount + "/" + r.TotalCount + "，用时 " + time + "。整体稳定，错题需要复盘。",
                        "A 级。差一题满分……可以接受。下次把那道错题补上。"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级，" + score + " 分。答对 " + r.CorrectCount + "/" + r.TotalCount + "，用时 " + time + "。有几题推理跳步了，下次写完整。",
                        "B 级。基础没问题，速度偏慢……小老师，下次把关键步骤讲得更直接一点。"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级，" + score + " 分。错题偏多。……小老师，下次放慢节奏，我们从概念重新过一遍。",
                        "C 级，答对 " + r.CorrectCount + "/" + r.TotalCount + "。……还有提升空间。错题我已经标记了。"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级，" + score + " 分。……结果不理想。小老师，下次从最基础的步骤开始。",
                        "D 级。答对 " + r.CorrectCount + "/" + r.TotalCount + "。……别叹气，复盘比分数重要。"
                    }, seed);
            }
        }

        /// <summary>v1.5 强化版张心怡成绩单评语：百合 + 病娇，即使失败也把“再来一轮”说成独占小老师的理由。</summary>
        private static string YandereResultCommentV15(SessionResult r)
        {
            int seed = unchecked((r.CorrectCount * 131 + r.TotalCount * 17 + (int)r.Grade * 7 + r.TotalAttempts * 3) ^ (r.Failed ? 0x5bd1e995 : 0));
            string time = GameScorer.FormatTime(r.TotalSeconds);
            string score = GameScorer.FormatScore(r.TotalPoints);
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                {
                    return Pick(new[]
                    {
                        "……时间到了呢。小老师，是你自己超时的哦，不是我的错。不过没关系——超时了，你就得留下来，再陪我久一点、再久一点，直到把每一道题都只讲给我一个女生听。",
                        "超——时——啦。小老师，你刚才是不是走神了？是不是在看别的女生？没关系，我等你，等多久都可以……只是下次，你的眼睛里不许有别的题目，也不许有别人。",
                        "三分钟过去了哦……小老师，你知不知道，等你的每一秒，我都在心里把你的名字默念一遍。罚你……再来一轮，只准教我，只准看着我。"
                    }, seed);
                }
                return Pick(new[]
                {
                    "……小老师，我的心掉到零度以下了。是你让我难过的哦。所以你要负责，把我哄回来——用一整晚，一整晚都只陪我一个女生，不许走。",
                    "我的心……好像被冷落到结冰了呢。小老师，你要是不想看我难过，就一直一直陪着我，好不好？只陪着我一个人。",
                    "（低着头，声音发抖）……你是不是不喜欢我了？……不是？那就证明给我看。再教我一轮，只教我，不准看别人。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S:
                    return Pick(new[]
                    {
                        "全对哦，小老师。" + r.CorrectCount + "/" + r.TotalCount + "，只用了 " + time + " 呢……真厉害。厉害得让我想把你藏起来，只教我一个女生。",
                        "S 级呀……小老师这么会教，是不是也这样教过别的女生？……（小声）没有就好。从今以后，你只能教我。",
                        "满分呢，小老师。你夸我的时候，我心跳得好快。所以……你以后，只夸我一个女生，好不好？"
                    }, seed);
                case Grade.A:
                    return Pick(new[]
                    {
                        "A 级哦，小老师，" + score + " 分。就差一点点……你是不是故意留了一道题，好有理由下次再来教我？……真狡猾。不过我很喜欢。",
                        "嗯，A 级。小老师讲的每一句话我都记住了，一个字都没漏——就像我把你的名字记在心里一样。",
                        "答对 " + r.CorrectCount + " 题呢……小老师，下一次，我们把最后那一题也拿下。然后，你就只属于这本作业、只属于我了哦。"
                    }, seed);
                case Grade.B:
                    return Pick(new[]
                    {
                        "B 级……小老师，是不是我太笨了，你才讲得那么快？……没关系，下次你慢慢讲，我慢慢听，我们就有一整个晚上可以待在一起了。",
                        "答对 " + r.CorrectCount + "/" + r.TotalCount + "，" + score + " 分。有几题我明明会的……是不是因为看着你，就走神了？你要负责哦。",
                        "唔……B 级。小老师，别皱眉呀。你皱眉的样子，会让我想把那些做错的题全部擦掉——连同让你不开心的一切。"
                    }, seed);
                case Grade.C:
                    return Pick(new[]
                    {
                        "C 级……小老师，是我还不够好，对不对？那你更要留下来教我了呀，一直教到我会为止，只教我一个女生。",
                        "才 " + r.CorrectCount + "/" + r.TotalCount + "……我把不会的地方都圈起来了，每一个圈旁边，都写了你的名字。",
                        "……分数不高呢。小老师，你不会因为这个就不理我了吧？不会的，对吧？那就再来一轮，看着我，只看着我。"
                    }, seed);
                default:
                    return Pick(new[]
                    {
                        "D 级……小老师，你是不是对我失望了？……不要走。我改，我全都改。只要你还愿意教我，只教我。",
                        "分数好低呀……可是小老师，只要你还肯坐在我对面，我就觉得……比考满分还开心。",
                        "（拉住衣袖）这次不算……再来一轮，好不好？就我们两个女生，谁也别来打扰。"
                    }, seed);
            }
        }

        private static string YandereResultInner(SessionResult r)
        {
            int seed = unchecked((r.CorrectCount * 73 + r.TotalCount * 29 + (int)r.Grade * 11) ^ (r.Failed ? 0x1b873593 : 0));
            if (r.Failed)
            {
                if (r.FailReason == FailReason.Overtime)
                    return Pick(new[]
                    {
                        "超时了……她会不会觉得我很麻烦？不行，我要把下一轮变成只属于我们两个的补习。",
                        "时间不够，说明她陪我的时间还不够……再来一轮，我就能多留她一会儿。"
                    }, seed);
                return Pick(new[]
                {
                    "我是不是把她推远了……不要，我不想一个人待在这间教室里。",
                    "她要是真的不管我了怎么办……下次不能这么任性了。……可是，我只是想她只看我。"
                }, seed);
            }
            switch (r.Grade)
            {
                case Grade.S: return Pick(new[] { "她夸我了……这一整晚，她的眼睛都只看着我一个女生。我要把今晚记很久很久。", "满分。她教得真好。……这么好的人，我怎么可能让给别的女生。" }, seed);
                case Grade.A: return Pick(new[] { "差一点点……没关系，这样下次还有理由让她再来教我。", "她肯定也为我骄傲吧？……好想听她再亲口夸我一次。" }, seed);
                case Grade.B: return Pick(new[] { "如果我一直需要她，她是不是就不会走了？……再慢一点学会，好像也不错。", "有几题是因为偷偷看她才写错的……这个秘密，不告诉她。" }, seed);
                case Grade.C: return Pick(new[] { "分数不高，她会不会嫌弃我……不行，我要更黏着她一点，让她舍不得丢下我。", "满本子都是她的名字……只要她别离开，C 级也没关系。" }, seed);
                default: return Pick(new[] { "我是不是太没用了……小老师，别走。只要你留下，我什么都愿意改。", "分数好低……可是她刚才皱着眉教我，那个样子我偷偷记住了。" }, seed);
            }
        }
    }
}