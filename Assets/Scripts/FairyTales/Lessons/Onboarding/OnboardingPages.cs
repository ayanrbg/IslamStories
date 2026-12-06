using System.Collections.Generic;
using FairyTales.UI.Core;

namespace FairyTales.Lessons
{
    /// <summary>
    /// A text in the three lesson languages; {childName} and {m:…|f:…} resolve like tale text,
    /// {childGen} is the Russian genitive («для Айши», «Возраст Амира»).
    /// </summary>
    public readonly struct Tr
    {
        public readonly string ru, kz, en;
        public Tr(string ru, string kz, string en) { this.ru = ru; this.kz = kz; this.en = en; }
        public bool Empty => string.IsNullOrEmpty(en);
        public static implicit operator Tr((string ru, string kz, string en) t) => new(t.ru, t.kz, t.en);

        public override string ToString()
        {
            if (Empty) return "";
            var lang = LessonStrings.Lang;
            var s = lang switch { "ru" => ru, "kz" => kz, _ => en };
            if (s.Contains("{childGen}"))
                s = s.Replace("{childGen}", ChildNameForms.ForDedication(TaleText.ChildName, TaleText.ChildGender, lang));
            return TaleText.Resolve(s);
        }
    }

    public enum OnboardingKind { Choice, Check, Info, Planning, Plan, Hero, Permissions, Reminders, Paywall }

    public class OnboardingOption
    {
        public string id;
        public Tr text;
        public OnboardingOption(string id, Tr text) { this.id = id; this.text = text; }
    }

    /// <summary>One row of chips: a single answer, or up to <see cref="max"/> of them.</summary>
    public class OnboardingGroup
    {
        public string id;
        public Tr label;
        public bool multi;
        public int max = 1;
        public string[] defaults = System.Array.Empty<string>();
        public List<OnboardingOption> options = new();
    }

    public class OnboardingPage
    {
        public string id;
        /// <summary>Picture in Resources/Onboarding/art; with <see cref="kid"/> the _girl/_boy variant.</summary>
        public string picture;
        public bool kid;
        public OnboardingKind kind;
        public Tr kicker, title, text, primary, secondary;
        public List<OnboardingGroup> groups = new();
        /// <summary>Check pages: sprites in Resources, the right one at <see cref="correct"/>.</summary>
        public string[] tiles;
        public int correct;
        /// <summary>A single-answer page moves on by itself after the tap.</summary>
        public bool auto;
    }

    /// <summary>
    /// The new onboarding after the name and gender (plan §2.10): age, what the child already
    /// knows (a two-question check and yes/no questions with a scene each), «5 minutes a day»,
    /// goals, minutes and time of day, «the plan for {name}», the hero, permissions, reminders
    /// and the paywall with the trial timeline. A placeholder in content: the scenes are put
    /// together from approved art (Tools/games/onboard.js); the Kazakh needs a native pass.
    /// </summary>
    public static class OnboardingPages
    {
        private static readonly Tr Next = ("Дальше", "Әрі қарай", "Next");
        private static readonly Tr Later = ("Позже", "Кейін", "Later");

        private static OnboardingGroup YesNo(string id) => new()
        {
            id = id,
            options =
            {
                new("yes", ("Да", "Иә", "Yes")),
                new("no", ("Нет", "Жоқ", "No")),
                new("unsure", ("Не знаю", "Білмеймін", "Not sure")),
            },
        };

        private static OnboardingPage Question(string id, string picture, Tr title) => new()
        {
            id = id, picture = picture, kind = OnboardingKind.Choice, auto = true, title = title,
            groups = { YesNo(id) },
        };

        public static List<OnboardingPage> All() => new()
        {
            new()
            {
                id = "age", picture = "kid", kid = true, kind = OnboardingKind.Choice, auto = true,
                title = ("Возраст {childGen}", "{childName} нешеде?", "How old is {childName}?"),
                text = ("Подберём игры и задания по возрасту", "Ойындар мен тапсырмаларды жасына қарай таңдаймыз", "We'll match the games to the age"),
                groups =
                {
                    new()
                    {
                        id = "age",
                        options =
                        {
                            new("2", ("2", "2", "2")), new("3", ("3", "3", "3")), new("4", ("4", "4", "4")),
                            new("5", ("5", "5", "5")), new("6", ("6", "6", "6")), new("7", ("7", "7", "7")),
                            new("8", ("8+", "8+", "8+")),
                        },
                    },
                },
            },
            new()
            {
                id = "knows", picture = "knows", kind = OnboardingKind.Info,
                title = ("Что {childName} уже знает?", "{childName} не біледі?", "What does {childName} already know?"),
                text = ("Два коротких вопроса — так мы поймём, с чего начать. Дайте телефон ребёнку.",
                    "Екі қысқа сұрақ — қайдан бастайтынымызды түсінеміз. Телефонды балаға беріңіз.",
                    "Two quick questions show us where to start. Hand the phone to your child."),
                primary = ("Играть", "Ойнау", "Play"),
            },
            new()
            {
                id = "check_word", picture = "knows", kind = OnboardingKind.Check,
                title = ("Где корова?", "Сиыр қайда?", "Where is the cow?"),
                tiles = new[] { "Games/animals/art/bee", "Games/animals/art/cow", "Games/animals/art/elephant" },
                correct = 1,
            },
            new()
            {
                id = "check_letter", picture = "letters", kind = OnboardingKind.Check,
                title = ("Где буква ب?", "ب әрпі қайда?", "Where is the letter ب?"),
                tiles = new[] { "Games/letters/art/ta", "Games/letters/art/alif", "Games/letters/art/ba" },
                correct = 2,
            },
            Question("bismillah", "bismillah", ("{childName} говорит «Бисмиллях» перед едой?",
                "{childName} тамақ алдында «Бисмиллә» дей ме?", "Does {childName} say «Bismillah» before eating?")),
            Question("salam", "salam", ("{childName} здоровается «Ассаляму алейкум»?",
                "{childName} «Ассаләму ағалейкум» деп сәлемдесе ме?", "Does {childName} greet with «Assalamu alaikum»?")),
            Question("letters", "letters", ("{childName} узнаёт арабские буквы?",
                "{childName} араб әріптерін таныды ма?", "Does {childName} recognise Arabic letters?")),
            Question("fatiha", "fatiha", ("{childName} знает суру «Аль-Фатиха»?",
                "{childName} «Әл-Фатиха» сүресін біледі ме?", "Does {childName} know Surah Al-Fatiha?")),
            Question("wudu", "wudu", ("{childName} делает омовение вместе с вами?",
                "{childName} сізбен бірге дәрет ала ма?", "Does {childName} do wudu with you?")),
            Question("prophets", "prophets", ("{childName} {m:слышал|f:слышала} истории пророков?",
                "{childName} пайғамбарлар туралы әңгімелерді естіді ме?", "Has {childName} heard the stories of the prophets?")),
            new()
            {
                id = "five_min", picture = "five_min", kid = true, kind = OnboardingKind.Info,
                title = ("5 минут в день достаточно", "Күніне 5 минут жеткілікті", "5 minutes a day is enough"),
                text = ("Короткие занятия каждый день запоминаются лучше, чем долгие раз в неделю. Слова возвращаются через 1, 3, 7 и 14 дней.",
                    "Күнделікті қысқа сабақ аптасына бір рет ұзақ сабақтан жақсы есте қалады. Сөздер 1, 3, 7 және 14 күннен кейін қайталанады.",
                    "Short daily sessions stick better than a long one once a week. Words come back after 1, 3, 7 and 14 days."),
                primary = Next,
            },
            new()
            {
                id = "goals", picture = "goals", kind = OnboardingKind.Choice,
                title = ("Что для вас важнее всего?", "Сіз үшін ең маңыздысы не?", "What matters most to you?"),
                text = ("Выберите до трёх", "Үшке дейін таңдаңыз", "Pick up to three"),
                primary = Next,
                groups =
                {
                    new()
                    {
                        id = "goals", multi = true, max = 3,
                        options =
                        {
                            new("letters", ("Арабские буквы", "Араб әріптері", "Arabic letters")),
                            new("quran", ("Коран", "Құран", "Quran")),
                            new("adab", ("Дуа и адаб", "Дұға мен әдеп", "Dua and adab")),
                            new("salah", ("Намаз", "Намаз", "Salah")),
                            new("habits", ("Хорошие привычки", "Жақсы әдеттер", "Good habits")),
                            new("prophets", ("Истории пророков", "Пайғамбарлар хикаялары", "Prophets' stories")),
                        },
                    },
                },
            },
            new()
            {
                id = "minutes", picture = "minutes", kind = OnboardingKind.Choice,
                title = ("Сколько времени в день?", "Күніне қанша уақыт?", "How much time a day?"),
                primary = Next,
                groups =
                {
                    new()
                    {
                        id = "minutes", defaults = new[] { "10" },
                        options =
                        {
                            new("5", ("5 минут", "5 минут", "5 minutes")),
                            new("10", ("10 минут", "10 минут", "10 minutes")),
                            new("20", ("20 минут", "20 минут", "20 minutes")),
                        },
                    },
                    new()
                    {
                        id = "time", defaults = new[] { "evening" },
                        label = ("Когда удобнее?", "Қашан ыңғайлы?", "When suits you?"),
                        options =
                        {
                            new("morning", ("Утром", "Таңертең", "Morning")),
                            new("day", ("Днём", "Күндіз", "Afternoon")),
                            new("evening", ("Вечером", "Кешке", "Evening")),
                            new("bedtime", ("Перед сном", "Ұйқы алдында", "Bedtime")),
                        },
                    },
                },
            },
            new()
            {
                id = "planning", picture = "plan", kid = true, kind = OnboardingKind.Planning,
                title = ("Составляем план для {childGen}…", "{childName} үшін жоспар құрып жатырмыз…", "Making a plan for {childName}…"),
            },
            new()
            {
                id = "plan", picture = "plan", kid = true, kind = OnboardingKind.Plan,
                title = ("План для {childGen} на 4 недели", "{childName} үшін 4 аптаға жоспар", "{childName}'s plan for 4 weeks"),
                primary = Next,
            },
            new()
            {
                id = "hero", picture = "hero", kid = true, kind = OnboardingKind.Hero,
                title = ("Сделаем героя", "Кейіпкер жасайық", "Let's make the hero"),
                text = ("Лицо {childGen} на нарисованном герое — по фото или из готовых. Фото остаётся на телефоне.",
                    "Суреттегі кейіпкерде {childName} бет-әлпеті — фотодан немесе дайындардан. Фото телефонда қалады.",
                    "{childName}'s face on the drawn hero, from a photo or a ready one. The photo stays on the phone."),
                primary = ("Сделать героя", "Кейіпкер жасау", "Make the hero"),
                secondary = Later,
            },
            new()
            {
                id = "permissions", picture = "permissions", kid = true, kind = OnboardingKind.Permissions,
                title = ("Камера и микрофон", "Камера мен микрофон", "Camera and microphone"),
                text = ("Камера — для фото героя. Микрофон — чтобы {childName} {m:повторял|f:повторяла} слова вслух. Ничего не отправляем на сервер.",
                    "Камера — кейіпкердің фотосы үшін. Микрофон — {childName} сөздерді дауыстап қайталауы үшін. Серверге ештеңе жібермейміз.",
                    "The camera is for the hero's photo, the microphone for saying words aloud. Nothing goes to a server."),
                primary = ("Разрешить", "Рұқсат беру", "Allow"),
                secondary = Later,
            },
            new()
            {
                id = "reminders", picture = "reminders", kid = true, kind = OnboardingKind.Reminders,
                title = ("Когда напомнить о занятии?", "Сабақ туралы қашан еске салайық?", "When shall we remind you?"),
                primary = ("Напоминать", "Еске салу", "Remind me"),
                secondary = ("Не надо", "Керек емес", "No thanks"),
                groups =
                {
                    new()
                    {
                        id = "remind_time", defaults = new[] { "19:00" },
                        options =
                        {
                            new("08:00", ("08:00", "08:00", "08:00")), new("12:00", ("12:00", "12:00", "12:00")),
                            new("17:00", ("17:00", "17:00", "17:00")), new("19:00", ("19:00", "19:00", "19:00")),
                            new("20:30", ("20:30", "20:30", "20:30")),
                        },
                    },
                    new()
                    {
                        id = "remind_days", multi = true, max = 7,
                        defaults = new[] { "1", "2", "3", "4", "5", "6", "7" },
                        label = ("Дни недели", "Апта күндері", "Days"),
                        options =
                        {
                            new("1", ("Пн", "Дс", "Mo")), new("2", ("Вт", "Сс", "Tu")), new("3", ("Ср", "Ср", "We")),
                            new("4", ("Чт", "Бс", "Th")), new("5", ("Пт", "Жм", "Fr")), new("6", ("Сб", "Сн", "Sa")),
                            new("7", ("Вс", "Жс", "Su")),
                        },
                    },
                },
            },
            new()
            {
                id = "paywall", picture = "paywall", kind = OnboardingKind.Paywall,
                kicker = ("Для родителей", "Ата-аналарға", "For parents"),
                title = ("7 дней бесплатно", "7 күн тегін", "7 days free"),
                primary = ("Попробовать бесплатно", "Тегін көру", "Try it free"),
                secondary = ("Не сейчас", "Қазір емес", "Not now"),
            },
        };

        // ── texts the screen puts together ──

        public static readonly Tr Planning1 = ("Возраст", "Жасы", "Age");
        public static readonly Tr Planning2 = ("Что уже знает", "Не біледі", "What they know");
        public static readonly Tr Planning3 = ("Ваши цели", "Мақсаттарыңыз", "Your goals");
        public static readonly Tr Planning4 = ("Минуты в день", "Күніне минут", "Minutes a day");

        public static readonly Tr Week = ("Неделя {0}", "{0}-апта", "Week {0}");
        public static readonly Tr WeekAnimals = ("«Животные Корана», буквы алиф и ба", "«Құрандағы жануарлар», әлиф пен би әріптері", "«Animals of the Quran», letters alif and ba");
        public static readonly Tr WeekMeal = ("«Дастархан»: «Бисмиллях» и адаб еды", "«Дастархан»: «Бисмиллә» және тамақ әдебі", "«Dastarkhan»: Bismillah and table manners");
        public static readonly Tr WeekWash = ("«Чистота»: омовение по сунне", "«Тазалық»: сүннет бойынша жуыну", "«Cleanliness»: washing the sunnah way");
        public static readonly Tr WeekSounds = ("«Звуки животных», буквы та и са", "«Жануарлардың дыбыстары», ти мен си әріптері", "«Animal sounds», letters ta and tha");
        public static readonly Tr EveryDay = ("Каждый день", "Күн сайын", "Every day");
        public static readonly Tr EveryDayText = ("Повторяем старые слова и сказка перед сном", "Ескі сөздерді қайталау және ұйқы алдында ертегі", "Old words come back, and a bedtime tale");
        public static readonly Tr PlanFor = ("{0} в день · {1}", "Күніне {0} · {1}", "{0} a day · {1}");

        public static readonly Tr TrialToday = ("Сегодня", "Бүгін", "Today");
        public static readonly Tr TrialTodayText = ("Всё открыто: игры, сказки, Дерево", "Бәрі ашық: ойындар, ертегілер, Ағаш", "Everything open: games, tales, the Tree");
        public static readonly Tr TrialDay5 = ("День 5", "5-күн", "Day 5");
        public static readonly Tr TrialDay5Text = ("Напомним, что пробный период кончается", "Сынақ мерзімі бітетінін еске саламыз", "We remind you the trial is ending");
        public static readonly Tr TrialDay7 = ("День 7", "7-күн", "Day 7");
        public static readonly Tr TrialDay7Text = ("Первая оплата. Отменить можно раньше в магазине", "Алғашқы төлем. Дүкенде ертерек тоқтатуға болады", "First payment. Cancel earlier in the store");
        public static readonly Tr Yearly = ("Год", "Жыл", "Year");
        public static readonly Tr Monthly = ("Месяц", "Ай", "Month");
        public static readonly Tr Best = ("Выгоднее", "Тиімдірек", "Best value");
        public static readonly Tr PerWeek = ("≈ {0} в неделю", "≈ аптасына {0}", "≈ {0} a week");
        public static readonly Tr PerMonth = ("в месяц", "айына", "a month");
        public static readonly Tr PerYear = ("в год", "жылына", "a year");
        public static readonly Tr HeroDone = ("Дальше", "Әрі қарай", "Next");
    }
}
