namespace RapidOcrNet;

public interface ITextBox : IBoxPoints
{
    string Text { get; }
}