using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Asks multiple choice questions. Put this in the quiz scene only.
public class QuizScript : MonoBehaviour
{
    [Serializable]
    public class Question
    {
        [TextArea(2, 4)] public string question;
        public string[] answers = new string[4];
        [Range(0, 3)] public int correctIndex;

        public Question() { }

        public Question(string question, string a, string b, string c, string d, int correctIndex)
        {
            this.question = question;
            answers = new[] { a, b, c, d };
            this.correctIndex = correctIndex;
        }
    }

    [Header("UI")]
    [Tooltip("The quiz panel. Must NOT be the object this script is on.")]
    [SerializeField] private GameObject quizPanel;
    [SerializeField] private TMP_Text questionText;
    [Tooltip("The 4 answer buttons. Each needs a TMP text as a child.")]
    [SerializeField] private Button[] answerButtons = new Button[4];
    [SerializeField] private Color correctColor = new Color(0.35f, 0.75f, 0.35f);
    [SerializeField] private Color wrongColor = new Color(0.85f, 0.35f, 0.35f);
    [Tooltip("How long the right/wrong colours show before the panel closes.")]
    [SerializeField] private float feedbackSeconds = 1.5f;

    [Header("Jail settings")]
    [Tooltip("Turns a jailed player gets to roll their way out. After this they're free on the next turn.")]
    public int jailTurns = 3;
    [Tooltip("Rolls that free a player from jail.")]
    public int[] jailEscapeRolls = { 1, 6 };
    [Tooltip("How long the straight dash to the jail tile takes, in seconds. 0 = instant.")]
    public float jailMoveDuration = 0.3f;

    [Header("Questions")]
    [SerializeField] private List<Question> questions = DefaultQuestions();

    private readonly List<int> unused = new List<int>();
    private Color[] normalColors;

    void Awake()
    {
        normalColors = new Color[answerButtons.Length];
        for (int i = 0; i < answerButtons.Length; i++)
            normalColors[i] = answerButtons[i].image.color;

        if (quizPanel != null)
            quizPanel.SetActive(false);
    }

    // Shows a question and waits for an answer. onResult gets true if it was right.
    public IEnumerator AskQuestion(Action<bool> onResult)
    {
        if (questions == null || questions.Count == 0)
            questions = DefaultQuestions();

        Question q = questions[NextQuestionIndex()];

        // Shuffle the answer positions so the right one isn't always in the same place
        int[] order = { 0, 1, 2, 3 };
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        questionText.text = q.question;

        int chosen = -1;
        int correctButton = -1;

        for (int b = 0; b < answerButtons.Length; b++)
        {
            int answerIndex = order[b];
            if (answerIndex == q.correctIndex) correctButton = b;

            answerButtons[b].GetComponentInChildren<TMP_Text>().text = q.answers[answerIndex];
            answerButtons[b].image.color = normalColors[b];
            answerButtons[b].interactable = true;

            int buttonIndex = b;
            answerButtons[b].onClick.RemoveAllListeners();
            answerButtons[b].onClick.AddListener(() => chosen = buttonIndex);
        }

        quizPanel.SetActive(true);

        // Wait for the player to pick an answer
        yield return new WaitUntil(() => chosen >= 0);

        // Show right / wrong
        foreach (Button button in answerButtons)
            button.interactable = false;

        answerButtons[correctButton].image.color = correctColor;
        if (chosen != correctButton)
            answerButtons[chosen].image.color = wrongColor;

        yield return new WaitForSeconds(feedbackSeconds);

        quizPanel.SetActive(false);
        onResult?.Invoke(chosen == correctButton);
    }

    // Goes through every question once (in random order) before any repeats
    private int NextQuestionIndex()
    {
        if (unused.Count == 0)
            for (int i = 0; i < questions.Count; i++)
                unused.Add(i);

        int pick = UnityEngine.Random.Range(0, unused.Count);
        int index = unused[pick];
        unused.RemoveAt(pick);
        return index;
    }

    private static List<Question> DefaultQuestions()
    {
        return new List<Question>
        {
            new Question("Which symbol is used to start a single-line comment in C#?",
                "//", "##", "<!--", "**", 0),
            new Question("What does a loop do?",
                "Repeats code", "Deletes a variable", "Stops the program", "Saves a file", 0),
            new Question("Which data type stores whole numbers in C#?",
                "string", "int", "bool", "float", 1),
            new Question("What is the result of 7 % 3 in most programming languages?",
                "2", "1", "0", "3", 1),
            new Question("Which value can a bool variable have?",
                "Any number", "true or false", "Only text", "Only 0", 1),
            new Question("What is a bug?",
                "A mistake in the code", "A type of loop", "A fast computer", "A programming language", 0),
            new Question("What does an if statement do?",
                "Runs code only when a condition is true", "Repeats code forever", "Creates a new file", "Closes the program", 0),
            new Question("Which of these is a programming language?",
                "Python", "Photoshop", "Chrome", "Windows", 0),
            new Question("What is an array?",
                "A collection of items stored in order", "A kind of error", "A single number", "A game engine", 0),
            new Question("What does 'debugging' mean?",
                "Finding and fixing errors", "Adding new graphics", "Deleting all code", "Making the game faster", 0),
            new Question("In C#, what does the keyword 'void' on a method mean?",
                "It returns nothing", "It returns a number", "It is private", "It runs forever", 0),
            new Question("What is the index of the first item in an array in C#?",
                "1", "0", "-1", "10", 1)
        };
    }
}