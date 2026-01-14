$env:Path += ";C:\Program Files\Git\cmd"

write-host "Initializing Git Repository..."
git init

write-host "Adding files..."
git add .

write-host "Committing files..."
git commit -m "Initial commit - Project Setup"

write-host "Renaming branch to main..."
git branch -M main

write-host "Adding remote origin..."
# Check if remote exists first to avoid error
if (git remote | Select-String "origin") {
    git remote set-url origin https://github.com/nhlp/entegrasyonDataService
}
else {
    git remote add origin https://github.com/nhlp/entegrasyonDataService
}

write-host "Pushing to remote..."
git push -u origin main

write-host "Done!"
