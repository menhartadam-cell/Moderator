#Moderator de mesaje
Aplicatie consola in C#(.NET 10),Varianta B.Verifica mesaje dupa o lista
de cuvinte interzise si da un verdict unde:Permis(0 aparitii),Cenzurat(1-2)
sau Blocat(3 sau mai multe).
#rularea
Din folderul Moderator: `dotnet run`
## CE am facut 
Etapa 1;meniul si moderarea cu Regex, pe cuvant intreg
Etapa 2:adaugare si stergere de cuvinte, eveniment cu doi abonati, statistici
Etapa 3:validarea datelor, in clasa InputValidator
Etapa 4:cuvintele si jurnalul salvate in SQLite, moderare in lot din fisier
Bonusul :Export jurnalul in CSV
# Test
Optiunea 3 din meniu,cu fisier 'mesaje_test.txt'(60 de mesaje).
Cu lista initiala de cuvinte: 20 permise, 34 cenzurate, 6 blocate.
## Cum am lucrat
Prima data am citit cerintele proiectului, m-am uitat peste cursuri si am
incercat sa inteleg despre ce este vorba si ce am discutat la curs si la
laborator. Mi-am notat pe foaie ce functii am folosit in proiect.
## Ajutor folosit
Am folosit AI pentru indicii si explicatii, mai ales unde ma blocam,si
pentru verificarea proiectului fata de cerinte.
