"""Invoke the bundled renderer; tolerate its Windows profile cleanup file lock only."""
import os
import runpy
import sys
import tempfile

os.environ['PATH'] = r'C:\Program Files\LibreOffice\program;' + os.environ.get('PATH', '')
original = tempfile.TemporaryDirectory
class CleanupTolerantDirectory(original):
    def __init__(self, *args, **kwargs):
        kwargs['ignore_cleanup_errors'] = True
        super().__init__(*args, **kwargs)
tempfile.TemporaryDirectory = CleanupTolerantDirectory
script = r'C:\Users\Ramon\.codex\plugins\cache\openai-primary-runtime\documents\26.1026.10807\skills\documents\render_docx.py'
sys.argv[0] = script
runpy.run_path(script, run_name='__main__')
