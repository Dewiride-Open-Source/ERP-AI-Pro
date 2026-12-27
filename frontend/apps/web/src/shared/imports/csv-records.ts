export interface CsvRecord {
  readonly line: number;
  readonly cells: readonly string[];
  readonly fault: string | undefined;
}

const byteOrderMark = "\uFEFF";

const cellNeedingQuotes = /[",\r\n]/;

// A CSV file is read as RFC 4180 writes it (cells split by commas, a cell in double quotes may hold commas, line breaks and a
// doubled quote), with a line ending in CRLF, LF or CR alike. A record is named by the row a spreadsheet shows it on, where a
// person corrects it: a line break inside a cell starts no row, and a line without any text is a row but no record.
export function readCsvRecords(text: string): readonly CsvRecord[] {
  const content = text.startsWith(byteOrderMark) ? text.slice(byteOrderMark.length) : text;
  const reader = new RecordReader(content);
  for (let index = 0; index < content.length; index += 1) {
    index += reader.quoting ? reader.readQuoted(index) : reader.readPlain(index);
  }
  return reader.finish().filter((record) => !isBlank(record));
}

// Excel reads a file as UTF-8 only when it starts with a byte order mark, and RFC 4180 ends each line with CRLF.
export function csvText(records: readonly (readonly string[])[]): string {
  return `${byteOrderMark}${records.map((cells) => `${cells.map(csvCell).join(",")}\r\n`).join("")}`;
}

function csvCell(text: string): string {
  return cellNeedingQuotes.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}

function lineBreakLength(text: string, index: number): number {
  const character = text.charAt(index);
  if (character === "\r") return text.charAt(index + 1) === "\n" ? 2 : 1;
  return character === "\n" ? 1 : 0;
}

function isBlank(record: CsvRecord): boolean {
  return record.fault === undefined && record.cells.every((cell) => cell.trim() === "");
}

// Each read takes the character at an index and answers how many more characters it took with it: the second quote of a
// doubled quote, or the line feed of a CRLF.
class RecordReader {
  quoting = false;
  private readonly text: string;
  private readonly records: CsvRecord[] = [];
  private cells: string[] = [];
  private cell = "";
  private closedQuote = false;
  private fault: string | undefined;

  constructor(text: string) {
    this.text = text;
  }

  readQuoted(index: number): number {
    const character = this.text.charAt(index);
    const lineBreak = lineBreakLength(this.text, index);
    if (character === '"' && this.text.charAt(index + 1) === '"') {
      this.cell += '"';
      return 1;
    }
    if (character === '"') {
      this.quoting = false;
      this.closedQuote = true;
    } else if (lineBreak > 0) {
      this.cell += "\n";
      return lineBreak - 1;
    } else {
      this.cell += character;
    }
    return 0;
  }

  readPlain(index: number): number {
    const character = this.text.charAt(index);
    const lineBreak = lineBreakLength(this.text, index);
    if (lineBreak > 0) {
      this.endRecord();
      return lineBreak - 1;
    }
    if (character === ",") this.endCell();
    else if (character === '"') this.readQuoteMark();
    else if (!this.closedQuote) this.cell += character;
    else if (character.trim() !== "")
      this.fault ??= "a cell in double quotes has more text after its closing quote";
    return 0;
  }

  finish(): readonly CsvRecord[] {
    if (this.quoting) this.fault ??= "a cell opens a double quote that is never closed";
    const started = this.cell !== "" || this.cells.length > 0 || this.quoting || this.closedQuote;
    if (started || this.fault !== undefined) this.endRecord();
    return this.records;
  }

  private readQuoteMark(): void {
    if (this.cell.trim() === "" && !this.closedQuote) {
      this.quoting = true;
      this.cell = "";
      return;
    }
    this.fault ??=
      "a cell holds a double quote but does not start with one; put the whole cell in double quotes and write the quote twice";
  }

  private endCell(): void {
    this.cells.push(this.cell);
    this.cell = "";
    this.closedQuote = false;
  }

  private endRecord(): void {
    this.endCell();
    this.records.push({ line: this.records.length + 1, cells: this.cells, fault: this.fault });
    this.cells = [];
    this.fault = undefined;
  }
}
