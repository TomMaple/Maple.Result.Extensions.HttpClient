#!/usr/bin/env python3
"""Checks the formatting rules of the conventions that neither dotnet format nor ReSharper applies.

Usage:
  check_formatting.py [REPOSITORY_ROOT]

Prints one line per problem (`path:line: message`) and exits with 1 when there is any. It reads every C# file of the
repository that Git does not ignore. The rules are those of the shared conventions, "C#":
- A line has at most MAX_LINE_LENGTH characters.
- `&&` and `||` start a line, also in a short expression. A nested group in parentheses may stay on one line.
- `??` starts a line in a chain of three operands or more, and so does a `?? throw`.
- The `=>` of an expression-bodied method starts a line.
- A block of two one-line statements has no empty line before the second one when that is a control-flow statement (e.g., a
  `return`), unless the first one is a guard: a call of a method whose name starts with one of GUARD_PREFIXES.
- An awaited result goes into a variable before a member of it is used: no `(await …).Member`.
- In src/, an argument or a value of an object initializer is a simple expression: no call, object creation, `await`,
  conditional, comparison, logical expression or negation. A lambda, a `nameof`, the message of an exception, a
  `this(…)` or `base(…)` initializer and the initializer of a field may have any expression.

The code is read as tokens, without a compiler: the content of strings (with the expressions in an interpolated string),
comments and preprocessor lines are skipped. A rule that needs more than the tokens (e.g., the chained calls, the empty
line before a `return` of a longer block) is left to the review.

Python 3 without packages, as the other scripts of this folder.
"""

import os
import re
import subprocess
import sys

MAX_LINE_LENGTH = 160

TOKEN = re.compile(r'"[^"]*"|@?[A-Za-z_]\w*|\d[\w.]*|&&|\|\||\?\?=|\?\?|=>|==|!=|<=|>=|\?\.|::|\S')
IDENTIFIER = re.compile(r"@?[A-Za-z_]\w*$")
STRING_START = re.compile(r'(?P<prefix>[$@]*)(?P<quotes>"+)')
CLOSING = {")": "(", "]": "[", "}": "{"}

# Words before a parenthesis that is not the argument list of a call.
KEYWORDS = {
    "and", "as", "await", "case", "catch", "do", "else", "fixed", "for", "foreach", "if", "in", "is", "lock", "not", "or",
    "out", "ref", "return", "switch", "throw", "using", "when", "where", "while", "yield",
}
# Operators that look like a call, and whose operand is not evaluated.
OPERATORS = {"checked", "default", "nameof", "sizeof", "typeof", "unchecked"}
# Words that start a statement which leaves the block; the `yield` is one of `yield return` or `yield break`.
CONTROL_FLOW = {"break", "continue", "goto", "return", "throw", "yield"}
# The names of the methods that only throw on an invalid argument or state (e.g., ArgumentNullException.ThrowIfNull).
GUARD_PREFIXES = ("Ensure", "ThrowIf", "Validate")
TYPE_KEYWORDS = {"class", "enum", "extension", "interface", "record", "struct"}
NOT_SIMPLE = {
    "new": "an object creation", "await": "an await", "switch": "a switch", "is": "a comparison", "==": "a comparison",
    "!=": "a comparison", "<=": "a comparison", ">=": "a comparison", "&&": "a logical expression", "||": "a logical expression",
}


def end_of_string(text, start):
    """Returns the index after the string literal that starts at `start`."""
    match = STRING_START.match(text, start)
    quotes = len(match["quotes"])
    interpolated = "$" in match["prefix"]
    position = match.end()

    if quotes >= 3:
        # A raw string ends with as many quotes; an expression in it has no such run of quotes.
        end = text.find('"' * quotes, position)
        return len(text) if end < 0 else end + quotes

    if quotes == 2:
        return position

    verbatim = "@" in match["prefix"]

    while position < len(text):
        character = text[position]
        pair = text[position:position + 2]

        if character == '"' and not (verbatim and pair == '""'):
            return position + 1

        if (character == "\\" and not verbatim) or (verbatim and pair == '""') or (interpolated and pair == "{{"):
            position += 2
        elif interpolated and character == "{":
            position = end_of_hole(text, position)
        else:
            position += 1

    return position


def end_of_hole(text, start):
    """Returns the index after the expression in braces of an interpolated string, which can hold strings itself."""
    depth = 0
    position = start

    while position < len(text):
        if STRING_START.match(text, position):
            position = end_of_string(text, position)
            continue

        depth += {"{": 1, "}": -1}.get(text[position], 0)
        position += 1

        if depth == 0:
            break

    return position


def mask(text):
    """Blanks the strings, comments and preprocessor lines, and keeps every line break."""
    result = []
    position = 0

    while position < len(text):
        start = position
        is_string = False

        if text.startswith("//", position) or (text[position] == "#" and not text[text.rfind("\n", 0, position) + 1:position].strip()):
            end = text.find("\n", position)
            position = len(text) if end < 0 else end
        elif text.startswith("/*", position):
            end = text.find("*/", position + 2)
            position = len(text) if end < 0 else end + 2
        elif STRING_START.match(text, position):
            is_string = True
            position = end_of_string(text, position)
        elif text[position] == "'":
            is_string = True
            position = re.compile(r"'(\\.[^']*|[^'])'|'").match(text, position).end()
        else:
            result.append(text[position])
            position += 1
            continue

        blank = re.sub(r"[^\n]", " ", text[start:position])
        result.append(f'"{blank[1:-1]}"' if is_string and len(blank) > 1 else blank)

    return "".join(result)


class Code:
    """The tokens of a file, with their line and the bracket that holds them."""

    def __init__(self, text):
        masked = mask(text)
        self.tokens = []
        self.lines = []
        self.starts_line = []
        self.parents = []
        self.closing = {}
        self.openings = {}
        line, position, previous_line = 1, 0, 0
        stack = []

        for match in TOKEN.finditer(masked):
            line += masked.count("\n", position, match.start())
            position = match.start()
            token = match.group()
            index = len(self.tokens)

            if token in CLOSING and stack and self.tokens[stack[-1]] == CLOSING[token]:
                opening = stack.pop()
                self.closing[opening] = index
                self.openings[index] = opening

            self.tokens.append(token)
            self.lines.append(line)
            self.starts_line.append(line != previous_line)
            self.parents.append(stack[-1] if stack else None)
            previous_line = line

            if token in CLOSING.values():
                stack.append(index)

    def token(self, index):
        return self.tokens[index] if 0 <= index < len(self.tokens) else ""

    def siblings_before(self, index, stops):
        """Returns the tokens in the same bracket before `index`, back to one of `stops`; the content of a bracket is left out."""
        siblings = []
        index -= 1

        while index >= 0:
            if index in self.openings:
                if self.tokens[index] == "}":
                    break
                index = self.openings[index]
            elif index in self.closing or self.tokens[index] in stops:
                break

            siblings.append(index)
            index -= 1

        return siblings

    def is_call(self, index):
        """Tells whether the parenthesis at `index` opens the argument list of a call, a creation or a declaration."""
        before = self.token(index - 1)

        if self.tokens[index] != "(":
            return False

        if before == ">":
            return self.name_of_call(index) is not None

        return bool(IDENTIFIER.match(before)) and before not in KEYWORDS and before not in OPERATORS

    def name_of_call(self, index):
        """Returns the name before the parenthesis at `index`, without its type arguments."""
        index -= 1

        if self.token(index) == ">":
            depth = 0

            while index >= 0:
                depth += {">": 1, "<": -1}.get(self.tokens[index], 0)
                index -= 1

                if depth == 0:
                    break

        name = self.token(index)
        return name if IDENTIFIER.match(name) and name not in KEYWORDS else None

    def is_attribute(self, index):
        """Tells whether the bracket at `index` opens an attribute list."""
        return self.tokens[index] == "[" and self.token(index - 1) in {"", "{", "}", ";", "]", "(", ","}

    def ancestors(self, index):
        while (index := self.parents[index]) is not None:
            yield index

    def is_type_body(self, index):
        return self.tokens[index] == "{" and any(self.tokens[i] in TYPE_KEYWORDS for i in self.siblings_before(index, {";"}))

    def is_declaration_value(self, index):
        """Tells whether the token is in the initializer of a field, or in the header of a type (e.g., the arguments of its base)."""
        for ancestor in [index, *self.ancestors(index)]:
            parent = self.parents[ancestor]

            if parent is None or self.is_type_body(parent):
                before = {self.tokens[i] for i in self.siblings_before(ancestor, {";"})}
                return "=" in before and "=>" not in before or bool(before & TYPE_KEYWORDS)

        return False

    def is_object_initializer(self, index):
        """Tells whether the brace at `index` follows `new Type(…)`, `new()` or `with`."""
        if self.tokens[index] != "{":
            return False

        before = [self.tokens[i] for i in self.siblings_before(index, {";", "=", "=>", ",", "return"})]
        return "with" in before[:1] or "new" in before


def split_arguments(code, start):
    """Yields the first and the last index (exclusive) of each argument or value in the bracket that opens at `start`."""
    first = start + 1

    for index in range(start + 1, code.closing[start] + 1):
        is_end = index == code.closing[start]

        if is_end or (code.tokens[index] == "," and code.parents[index] == start):
            if index > first:
                yield first, index
            first = index + 1


def find_complexity(code, first, last):
    """Returns what makes the argument more than a simple expression, or None."""
    # The name of a named argument, or the member of an initializer.
    if code.token(first + 1) in {":", "="} and IDENTIFIER.match(code.tokens[first]):
        first += 2

    if any(code.tokens[i] == "=>" and code.parents[i] == code.parents[first] for i in range(first, last)):
        return None

    index = first
    has_question = False

    while index < last:
        token = code.tokens[index]

        if token == "[" and index == first and code.is_attribute(index):
            index = code.closing.get(index, index)
        elif token in OPERATORS and code.token(index + 1) == "(":
            index = code.closing.get(index + 1, index + 1)
        elif token in NOT_SIMPLE:
            return NOT_SIMPLE[token]
        elif token == "(" and code.is_call(index):
            return "a call"
        elif token == "!" and code.token(index - 1) in {"(", ",", "=", ":", "?", "&&", "||", "??", "{", "["}:
            return "a negation"
        elif token == "?":
            has_question = True
        elif token == ":" and has_question:
            return "a conditional"

        index += 1

    return None


def check_logic(code):
    for index, token in enumerate(code.tokens):
        if token not in {"&&", "||"} or code.starts_line[index]:
            continue

        parent = code.parents[index]
        is_group = parent is not None and code.tokens[parent] == "(" and not code.is_call(parent) \
            and code.token(parent - 1) not in {"if", "while", "when", "for"}

        if not (is_group and code.lines[parent] == code.lines[code.closing.get(parent, parent)]):
            yield code.lines[index], f"`{token}` starts a new line, one operand per line"


def check_coalescing(code):
    chains = {}

    for index, token in enumerate(code.tokens):
        if token != "??":
            continue

        if code.token(index + 1) == "throw" and not code.starts_line[index]:
            yield code.lines[index], "`?? throw` starts a new line"

        before = code.siblings_before(index, {";", ",", "=", "=>", ":", "?", "return"})
        chains.setdefault((code.parents[index], before[-1] if before else index), []).append(index)

    for chain in chains.values():
        for index in chain if len(chain) > 1 else []:
            if not code.starts_line[index] and code.token(index + 1) != "throw":
                yield code.lines[index], "`??` starts a new line in a chain of three operands or more"


def check_method_arrows(code):
    for index, token in enumerate(code.tokens):
        parent = code.parents[index]

        if token != "=>" or code.starts_line[index] or (parent is not None and code.tokens[parent] != "{"):
            continue

        if parent is not None and code.token(parent - 1) == "switch":
            continue

        before = code.siblings_before(index, {";", ","})
        is_method = any(code.is_call(i) or code.tokens[i] == "operator" for i in before)

        if is_method and not any(code.tokens[i] == "=" for i in before):
            yield code.lines[index], "the `=>` of a method starts a new line"


def is_guard(code, first, last):
    """Tells whether the statement between the two indexes is a call that only throws, whose result is not used."""
    calls = [i for i in range(first, last) if code.parents[i] == code.parents[first] and code.is_call(i)]
    return len(calls) == 1 and "=" not in code.tokens[first:calls[0]] and code.name_of_call(calls[0]).startswith(GUARD_PREFIXES)


def check_short_blocks(code, text_lines):
    for start, end in code.closing.items():
        ends = [i for i in range(start + 1, end) if code.tokens[i] == ";" and code.parents[i] == start]

        if code.tokens[start] != "{" or len(ends) != 2 or ends[1] != end - 1:
            continue

        first, second = start + 1, ends[0] + 1
        line = code.lines[start]

        # The brace, the first statement, the empty line, the second statement and the closing brace, each on its line.
        has_empty_line = [code.lines[i] - line for i in (first, ends[0], second, ends[1], end)] == [1, 1, 3, 3, 4] \
            and not text_lines[line + 1].strip()

        if has_empty_line and code.tokens[second] in CONTROL_FLOW and not is_guard(code, first, ends[0]):
            yield line + 2, f"no empty line before the `{code.tokens[second]}` of a block of two one-line statements"


def check_awaited_members(code):
    for index, end in code.closing.items():
        if code.tokens[index] == "(" and code.token(index + 1) == "await" and not code.is_call(index) and code.token(end + 1) in {".", "?.", "["}:
            yield code.lines[index], "the awaited result goes into a variable before a member of it is used"


def check_arguments(code):
    for index in code.closing:
        is_call = code.is_call(index)

        if not is_call and not code.is_object_initializer(index):
            continue

        name = code.name_of_call(index) if is_call else ""

        if name in {"this", "base"} or name.endswith("Exception") or any(code.is_attribute(i) for i in code.ancestors(index)):
            continue

        if code.is_declaration_value(index):
            continue

        for first, last in split_arguments(code, index):
            complexity = find_complexity(code, first, last)

            if complexity is not None:
                yield code.lines[first], f"{complexity} in an argument or an initializer goes into a variable first"


def check_file(path, text):
    text_lines = text.split("\n")

    for number, line in enumerate(text_lines, 1):
        if len(line) > MAX_LINE_LENGTH:
            yield number, f"the line has {len(line)} characters, more than {MAX_LINE_LENGTH}"

    code = Code(text)
    checks = [check_logic, check_coalescing, check_method_arrows, check_awaited_members]

    if path.startswith("src/"):
        checks.append(check_arguments)

    for check in checks:
        yield from check(code)

    yield from check_short_blocks(code, text_lines)


def main(args):
    if len(args) > 1:
        sys.exit(__doc__)

    root = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
    command = ["git", "-C", root, "ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", "*.cs"]
    listed = subprocess.run(command, check=True, capture_output=True, encoding="utf-8").stdout
    paths = sorted(path for path in set(listed.split("\0")) if path and os.path.isfile(os.path.join(root, path)))
    problems = 0

    for path in paths:
        with open(os.path.join(root, path), encoding="utf-8-sig") as file:
            text = file.read()

        for line, message in sorted(set(check_file(path, text))):
            print(f"{path}:{line}: {message}")
            problems += 1

    print(f"{len(paths)} C# files checked: {problems} problem(s).")
    sys.exit(1 if problems or not paths else 0)


if __name__ == "__main__":
    main(sys.argv[1:])
